using FoxyModa.Identity.Application;
using FoxyModa.Identity.Domain;
using FoxyModa.Identity.Infrastructure;
using Microsoft.EntityFrameworkCore;
using System.Security.Cryptography;

internal static class MobileChecks
{
    private sealed class Clock : TimeProvider
    {
        public DateTimeOffset Now = DateTimeOffset.UtcNow;
        public override DateTimeOffset GetUtcNow() => Now;
    }
    private sealed class Inbox : IMobileDelivery
    {
        public string Code = "";
        public bool Fail;
        public Task SendAsync(string mobile, string code, CancellationToken ct)
        {
            Code = code;
            if (Fail) throw new HttpRequestException();
            return Task.CompletedTask;
        }
    }
    public static async Task Run(DbContextOptions<IdentityDbContext> options, Action<bool,string> check)
    {
        const string number = "09120000066";
        var clock = new Clock();
        var settings = new OtpSettings(RandomNumberGenerator.GetBytes(32), "v66", "Test only");
        var box = new Inbox();
        async Task<AccessResult> Call(Func<MobileAccess,Task<AccessResult>> act)
        {
            await using var db = new IdentityDbContext(options);
            return await act(new MobileAccess(db, settings, box, clock));
        }
        Task<AccessResult> Send() => Call(s => s.RequestAsync(number));
        Task<AccessResult> Verify(Guid id) => Call(s => s.VerifyAsync(number, id, box.Code));
        var sends = await Task.WhenAll(Send(), Send());
        var id = sends.Single(r => r.State == AccessState.Sent).Id;
        check(sends.Count(r => r.State == AccessState.Throttled) == 1, "parallel send serialized");
        check((await Call(s => s.RequestAsync("+۹۸۹۱۲۰۰۰۰۰۶۶"))).State == AccessState.Throttled, "normalized cooldown");
        check((await Call(s => s.VerifyAsync("09120000067", id, box.Code))).State == AccessState.Invalid, "bound mobile");
        var verifies = await Task.WhenAll(Verify(id), Verify(id));
        var proof = verifies.Single(r => r.State == AccessState.Consent).Proof!;
        check(verifies.Count(r => r.State == AccessState.Invalid) == 1, "OTP race one winner");
        Task<AccessResult> Register(bool accept, string version) => Call(s => s.RegisterAsync(number, id, proof, accept, version));
        check((await Register(false,"v66")).State == AccessState.Invalid && (await Register(true,"old")).State == AccessState.Invalid, "explicit current terms required");
        await using (var db = new IdentityDbContext(options))
            check(!await db.Set<UserContact>().AnyAsync(c => c.NormalizedValue == "+989120000066"), "no account before consent");
        var registrations = await Task.WhenAll(Register(true,"v66"), Register(true,"v66"));
        var signed = registrations.Single(r => r.State == AccessState.SignedIn);
        check(registrations.Count(r => r.State == AccessState.Invalid) == 1, "registration proof one use");
        await using (var db = new IdentityDbContext(options))
        {
            check(await db.Set<StoreSession>().AnyAsync(s => s.PublicId == signed.SessionId && s.Account == signed.Id), "session persisted");
            check(await db.Set<UserAccount>().AnyAsync(a => a.PublicId == signed.Id && a.TermsVersion == "v66" && a.TermsAcceptedAt != null), "terms recorded");
        }
        clock.Now = clock.Now.AddMinutes(1);
        id = (await Send()).Id;
        var logins = await Task.WhenAll(Verify(id), Verify(id));
        check(logins.Single(r => r.State == AccessState.SignedIn).Id == signed.Id && logins.Count(r => r.State == AccessState.Invalid) == 1, "existing user OTP race");
        clock.Now = clock.Now.AddMinutes(1);
        id = (await Send()).Id;
        var wrong = box.Code == "000000" ? "000001" : "000000";
        for (int i = 0; i < 5; i++)
            check((await Call(s => s.VerifyAsync(number,id,wrong))).State == AccessState.Invalid, $"wrong code {i+1}");
        check((await Verify(id)).State == AccessState.Invalid, "attempt limit persisted");
        clock.Now = clock.Now.AddMinutes(1);
        id = (await Send()).Id;
        clock.Now = clock.Now.AddMinutes(2);
        check((await Verify(id)).State == AccessState.Invalid, "expired at boundary");
        box.Fail = true;
        check((await Send()).State == AccessState.Unavailable, "failed delivery");
        await using (var db = new IdentityDbContext(options))
            check(await db.Set<MobileChallenge>().AnyAsync(c => c.Account == signed.Id && c.Step == OtpStep.Closed && c.Digest.Length == 0), "undelivered code cleared");
        box.Fail = false;
        clock.Now = clock.Now.AddMinutes(1);
        check((await Send()).State == AccessState.Throttled, "hourly cap");
        clock.Now = clock.Now.AddHours(1);
        id = (await Send()).Id;
        await using (var db = new IdentityDbContext(options))
        {
            var user = await db.Set<UserAccount>().SingleAsync(a => a.PublicId == signed.Id);
            user.SetActive(false, Guid.CreateVersion7());
            await db.SaveChangesAsync();
        }
        check(id != Guid.Empty && (await Verify(id)).State == AccessState.Invalid, "inactive account rejected after issuance");
    }
}
