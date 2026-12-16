using System.Security.Cryptography;
using System.Text;
using FoxyModa.Identity.Application;
using FoxyModa.Identity.Domain;
using Microsoft.EntityFrameworkCore;
using Npgsql;

namespace FoxyModa.Identity.Infrastructure;

// Scoped per HTTP request. Same transaction lock serializes first use, retries and consumption.
public sealed class MobileAccess(IdentityDbContext db, OtpSettings settings, IMobileDelivery delivery, TimeProvider clock)
{
    private static readonly AccessResult Invalid = new(AccessState.Invalid);
    private byte[] Hash(string data) => HMACSHA256.HashData(settings.Key, Encoding.UTF8.GetBytes(data));
    private byte[] Sign(string mobile, Guid nonce, OtpStep step, string value) =>
        Hash(step == OtpStep.AcceptTerms
            ? $"storefront:{mobile}:{nonce:N}:{step}:{value}:{settings.TermsVersion.Length}:{settings.TermsVersion}:{settings.TermsText}"
            : $"storefront:{mobile}:{nonce:N}:{step}:{value}");

    private async Task<MobileChallenge?> Lock(string mobile, bool create, CancellationToken ct)
    {
        var hash = Hash("mobile:" + mobile);
        var key = Convert.ToHexString(hash);
        var lockId = System.Buffers.Binary.BinaryPrimitives.ReadInt64BigEndian(hash);
        await db.Database.ExecuteSqlInterpolatedAsync($"SELECT pg_advisory_xact_lock({lockId})", ct);
        var item = await db.Set<MobileChallenge>().SingleOrDefaultAsync(x => x.MobileKey == key, ct);
        if (item != null || !create) return item;
        return db.Add(new MobileChallenge(key)).Entity;
    }

    private Task<UserAccount?> Account(string mobile, CancellationToken ct) => db.Set<UserAccount>()
        .AsNoTracking().SingleOrDefaultAsync(a => a.Contacts.Any(c => c.Kind == ContactKind.Mobile && c.NormalizedValue == mobile), ct);

    public async Task<AccessResult> RequestAsync(string input, CancellationToken ct = default)
    {
        var mobile = ContactValue.Mobile(input);
        var code = RandomNumberGenerator.GetInt32(1_000_000).ToString("D6", System.Globalization.CultureInfo.InvariantCulture);
        Guid nonce;
        await using (var tx = await db.Database.BeginTransactionAsync(ct))
        {
            var item = (await Lock(mobile, true, ct))!;
            var account = await Account(mobile, ct);
            if (!item.Issue(clock.GetUtcNow(), account?.PublicId, (id, step) => Sign(mobile, id, step, code)))
                return new(AccessState.Throttled);
            nonce = item.Nonce;
            await db.SaveChangesAsync(ct);
            await tx.CommitAsync(ct);
        }
        // Do not hold database locks while waiting for the gateway.
        try { await delivery.SendAsync(mobile, code, ct); }
        catch (Exception e) when (e is HttpRequestException or OperationCanceledException or IOException or UnauthorizedAccessException)
        {
            db.ChangeTracker.Clear();
            await using var tx = await db.Database.BeginTransactionAsync();
            var item = await Lock(mobile, false, default);
            if (item?.Nonce == nonce) item.Close();
            await db.SaveChangesAsync();
            await tx.CommitAsync();
            return new(AccessState.Unavailable);
        }
        return new(AccessState.Sent, nonce);
    }

    public Task<AccessResult> VerifyAsync(string input, Guid nonce, string code, CancellationToken ct = default) =>
        code is { Length: 6 } && code.All(char.IsAsciiDigit) ? ConsumeAsync(input, nonce, code, false, ct) : Task.FromResult(Invalid);

    public Task<AccessResult> RegisterAsync(string input, Guid nonce, string proof, bool accepted, string version, CancellationToken ct = default) =>
        accepted && version == settings.TermsVersion && proof is { Length: 64 }
            ? ConsumeAsync(input, nonce, proof, true, ct) : Task.FromResult(Invalid);

    private async Task<AccessResult> ConsumeAsync(string input, Guid nonce, string secret, bool terms, CancellationToken ct)
    {
        var mobile = ContactValue.Mobile(input);
        await using var tx = await db.Database.BeginTransactionAsync(ct);
        var item = await Lock(mobile, false, ct);
        if (item == null) return Invalid;
        var step = item.Step;
        var now = clock.GetUtcNow();
        var result = Invalid;
        if (item.Consume(nonce, terms, now, Sign(mobile, nonce, step, secret)))
        {
            var user = await Account(mobile, ct);
            if (step == OtpStep.Register && user == null)
            {
                var proof = Convert.ToHexString(RandomNumberGenerator.GetBytes(32));
                item.RequireConsent(Sign(mobile, nonce, OtpStep.AcceptTerms, proof), now);
                result = new(AccessState.Consent, nonce, proof);
            }
            else if (step == OtpStep.AcceptTerms && user == null)
            {
                user = UserAccount.RegisterAfterVerification(mobile, settings.TermsVersion);
                db.Add(user);
                result = new(AccessState.SignedIn, user.PublicId, Version: user.Version);
            }
            else if (step == OtpStep.SignIn && user is { IsActive: true, Kind: AccountKind.Personal } && user.PublicId == item.Account)
                result = new(AccessState.SignedIn, user.PublicId, Version: user.Version);
        }
        try
        {
            if (result.State == AccessState.SignedIn)
            {
                var session = new StoreSession(result.Id, result.Version, now);
                db.Add(session);
                result = result with { SessionId = session.PublicId };
            }
            // Persist failed attempts as well as successful consumption.
            await db.SaveChangesAsync(ct);
            await tx.CommitAsync(ct);
            return result;
        }
        catch (DbUpdateException e) when (e.InnerException is PostgresException { SqlState: PostgresErrorCodes.UniqueViolation })
        { return Invalid; }
    }
}
