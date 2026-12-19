using System.Security.Claims;
using System.Security.Cryptography;
using System.Threading.RateLimiting;
using FoxyModa.Identity.Application;
using FoxyModa.Identity.Domain;
using FoxyModa.Identity.Infrastructure;
using Microsoft.AspNetCore.Authentication;
using Microsoft.AspNetCore.Authentication.Cookies;
using Microsoft.EntityFrameworkCore;

internal static class StorefrontAuth
{
    private const string Scheme = "Storefront";
    public static void AddStorefront(this WebApplicationBuilder builder)
    {
        var services = builder.Services;
        var config = builder.Configuration.GetSection("Otp");
        var dev = builder.Environment.IsDevelopment();
        var local = dev && config.GetValue<bool>("LocalInbox");
        var version = config["TermsVersion"] ?? (local ? "demo-1" : "");
        var text = config["TermsText"] ?? (local ? "این محیط فقط برای آزمایش است. با ساخت حساب آزمایشی و ثبت شماره برای ورود موافقم. از اطلاعات واقعی استفاده نمی‌کنم." : "");
        var key = local ? RandomNumberGenerator.GetBytes(32) : Convert.FromBase64String(config["Key"] ?? "");
        var ready = key.Length >= 32 && version.Trim().Length is > 0 and <= 64 && version == version.Trim() && !string.IsNullOrWhiteSpace(text);
        services.AddSingleton(TimeProvider.System);
        services.AddSingleton(new OtpSettings(key, version, text));
        services.AddScoped<MobileAccess>();
        if (local && ready) services.AddSingleton<IMobileDelivery, LocalInbox>();
        else if (ready && !config.GetValue<bool>("LocalInbox") && Uri.TryCreate(config["Gateway"], UriKind.Absolute, out var url)
            && url.Scheme == "https" && config["Token"] is string token && !string.IsNullOrWhiteSpace(token))
        {
            services.AddHttpClient("sms", client => client.Timeout = TimeSpan.FromSeconds(8))
                .ConfigurePrimaryHttpMessageHandler(() => new HttpClientHandler { AllowAutoRedirect = false, UseCookies = false });
            services.AddSingleton<IMobileDelivery>(s => new SmsGateway(s.GetRequiredService<IHttpClientFactory>(), url, token));
        }
        else services.AddSingleton<IMobileDelivery, DisabledDelivery>();
        services.AddAuthorization();
        services.AddAuthentication(Scheme).AddCookie(Scheme, options =>
        {
            options.Cookie.Name = dev ? "Foxy.Store.Dev" : "__Host-Foxy.Store";
            options.Cookie.HttpOnly = true;
            options.Cookie.Path = "/";
            options.Cookie.SameSite = SameSiteMode.Strict;
            options.Cookie.SecurePolicy = dev ? CookieSecurePolicy.SameAsRequest : CookieSecurePolicy.Always;
            options.ExpireTimeSpan = StoreSession.Lifetime;
            options.SlidingExpiration = false;
            // This scheme is API-only: never redirect an anonymous fetch to an HTML login page.
            options.Events.OnRedirectToLogin = context =>
            {
                context.Response.StatusCode = StatusCodes.Status401Unauthorized;
                context.Response.Headers.CacheControl = "no-store";
                return Task.CompletedTask;
            };
            options.Events.OnValidatePrincipal = async context =>
            {
                var db = context.HttpContext.RequestServices.GetRequiredService<IdentityDbContext>();
                if (!Guid.TryParse(context.Principal?.FindFirstValue(ClaimTypes.NameIdentifier), out var id)
                    || !Guid.TryParse(context.Principal.FindFirstValue("sid"), out var sid)
                    || !await ActiveSessions(db, id).AnyAsync(s => s.PublicId == sid, context.HttpContext.RequestAborted))
                {
                    context.RejectPrincipal();
                    await context.HttpContext.SignOutAsync(Scheme);
                }
            };
        });
        services.AddRateLimiter(options =>
        {
            options.RejectionStatusCode = 429;
            options.AddPolicy("mobile", context => RateLimitPartition.GetFixedWindowLimiter(
                context.Connection.RemoteIpAddress?.ToString() ?? "unknown", _ => new FixedWindowRateLimiterOptions
                { Window = TimeSpan.FromMinutes(1), PermitLimit = 30, QueueLimit = 0 }));
        });
    }

    private static IQueryable<StoreSession> ActiveSessions(IdentityDbContext db, Guid account) =>
        db.Set<StoreSession>().Where(s => s.Account == account && s.ExpiresAt > DateTimeOffset.UtcNow
            && db.Set<UserAccount>().Any(a => a.PublicId == account && a.IsActive
                && a.Kind == AccountKind.Personal && a.Version == s.AccountVersion));

    private sealed class DisabledDelivery : IMobileDelivery
    {
        public Task SendAsync(string mobile, string code, CancellationToken cancellation) => throw new InvalidOperationException();
    }
    internal record Input(string Mobile, Guid ChallengeId = default, string Code = "", string Proof = "", bool Accepted = false, string Version = "");
    public static void MapStorefront(this WebApplication app)
    {
        var group = app.MapGroup("/api/v1/auth").RequireRateLimiting("mobile");
        group.AddEndpointFilter(async (invocation, next) =>
        {
            var http = invocation.HttpContext;
            http.Response.Headers.CacheControl = "no-store";
            if (!HttpMethods.IsGet(http.Request.Method) && http.Request.Headers["X-Foxy-Store"] != "1") return Results.BadRequest();
            return await next(invocation);
        });
        group.MapGet("/me", (ClaimsPrincipal user) => user.Identity?.IsAuthenticated == true
            ? Results.Ok(new { accountId = user.FindFirstValue(ClaimTypes.NameIdentifier) }) : Results.Unauthorized());
        group.MapStoreProfiles();
        var sessions = group.MapGroup("/me/sessions").RequireAuthorization();
        sessions.MapGet("", async (ClaimsPrincipal user, IdentityDbContext db, CancellationToken ct) =>
        {
            var account = Guid.Parse(user.FindFirstValue(ClaimTypes.NameIdentifier)!);
            var current = Guid.Parse(user.FindFirstValue("sid")!);
            return await ActiveSessions(db, account)
                .OrderByDescending(s => s.PublicId == current).ThenByDescending(s => s.CreatedAt)
                .Select(s => new { id = s.PublicId, current = s.PublicId == current, s.CreatedAt, s.ExpiresAt })
                .ToListAsync(ct);
        });
        sessions.MapDelete("/{id:guid}", async Task<IResult> (Guid id, HttpContext http, IdentityDbContext db, CancellationToken ct) =>
        {
            var account = Guid.Parse(http.User.FindFirstValue(ClaimTypes.NameIdentifier)!);
            var deleted = await ActiveSessions(db, account).Where(s => s.PublicId == id).ExecuteDeleteAsync(ct);
            if (deleted == 0) return Results.NotFound();
            if (id == Guid.Parse(http.User.FindFirstValue("sid")!)) await http.SignOutAsync(Scheme);
            return Results.NoContent();
        });
        group.MapPost("/logout-all", async (HttpContext http, IdentityDbContext db, CancellationToken ct) =>
        {
            var account = Guid.Parse(http.User.FindFirstValue(ClaimTypes.NameIdentifier)!);
            await db.Set<StoreSession>().Where(s => s.Account == account).ExecuteDeleteAsync(ct);
            await http.SignOutAsync(Scheme);
            return Results.NoContent();
        }).RequireAuthorization();
        group.MapPost("/logout", async (HttpContext http, IdentityDbContext db, CancellationToken ct) =>
        {
            if (Guid.TryParse(http.User.FindFirstValue("sid"), out var sid))
                await db.Set<StoreSession>().Where(s => s.PublicId == sid).ExecuteDeleteAsync(ct);
            await http.SignOutAsync(Scheme);
            return Results.NoContent();
        });
        foreach (var operation in new[] { "request", "verify", "register" })
            group.MapPost("/" + operation, async Task<IResult> (Input body, MobileAccess service, IMobileDelivery delivery, OtpSettings options, HttpContext http, CancellationToken ct) =>
            {
                if (delivery is DisabledDelivery || options.Key.Length < 32 || string.IsNullOrWhiteSpace(options.TermsText)
                    || string.IsNullOrWhiteSpace(options.TermsVersion) || options.TermsVersion.Length > 64) return Results.StatusCode(503);
                if (body.Mobile is not { Length: > 0 and <= 32 }) return Results.BadRequest();
                string mobile;
                try { mobile = ContactValue.Mobile(body.Mobile); }
                catch (ArgumentException) { return Results.BadRequest(); }
                var result = operation switch
                {
                    "request" => await service.RequestAsync(mobile, ct),
                    "verify" => await service.VerifyAsync(mobile, body.ChallengeId, body.Code, ct),
                    _ => await service.RegisterAsync(mobile, body.ChallengeId, body.Proof, body.Accepted, body.Version, ct)
                };
                switch (result.State)
                {
                    case AccessState.Sent: return Results.Ok(new { challengeId = result.Id, resendIn = 60, expiresIn = 120 });
                    case AccessState.Throttled: return Results.StatusCode(429);
                    case AccessState.Unavailable: return Results.StatusCode(503);
                    case AccessState.Consent: return Results.Ok(new { result.Proof, options.TermsText, version = options.TermsVersion });
                    case AccessState.SignedIn:
                        var identity = new ClaimsIdentity([new Claim(ClaimTypes.NameIdentifier, result.Id.ToString()),
                            new Claim("sid", result.SessionId.ToString())], Scheme);
                        await http.SignInAsync(Scheme, new ClaimsPrincipal(identity));
                        return Results.Ok(new { accountId = result.Id });
                    default: return Results.BadRequest();
                }
            });
    }
}
