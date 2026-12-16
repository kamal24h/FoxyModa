using FoxyModa.SharedKernel;

namespace FoxyModa.Identity.Domain;

public enum OtpStep : short { Closed, SignIn, Register, AcceptTerms }

public sealed class MobileChallenge : Entity
{
    private MobileChallenge() { }
    public MobileChallenge(string key) => MobileKey = key;
    public string MobileKey { get; private set; } = null!;
    public Guid Nonce { get; private set; }
    public Guid? Account { get; private set; }
    public OtpStep Step { get; private set; }
    public byte[] Digest { get; private set; } = [];
    public DateTimeOffset WindowStart { get; private set; }
    public DateTimeOffset NextSend { get; private set; }
    public DateTimeOffset Deadline { get; private set; }
    public int Sends { get; private set; }
    public int Attempts { get; private set; }

    public bool Issue(DateTimeOffset now, Guid? account, Func<Guid, OtpStep, byte[]> sign)
    {
        if (now < NextSend) return false;
        if (now >= WindowStart.AddHours(1)) { WindowStart = now; Sends = 0; }
        if (Sends >= 5) return false;
        Sends++;
        NextSend = now.AddMinutes(1);
        Deadline = now.AddMinutes(2);
        Account = account;
        Step = account.HasValue ? OtpStep.SignIn : OtpStep.Register;
        Nonce = Guid.CreateVersion7();
        Digest = sign(Nonce, Step);
        Attempts = 0;
        return true;
    }

    public bool Consume(Guid nonce, bool terms, DateTimeOffset now, byte[] candidate)
    {
        if (nonce != Nonce || Step == OtpStep.Closed || terms != (Step == OtpStep.AcceptTerms)) return false;
        if (now >= Deadline) { Close(); return false; }
        if (!System.Security.Cryptography.CryptographicOperations.FixedTimeEquals(candidate, Digest))
        {
            if (++Attempts >= 5) Close();
            return false;
        }
        Close();
        return true;
    }

    public void RequireConsent(byte[] proofDigest, DateTimeOffset now)
    {
        if (Step != OtpStep.Closed || Account.HasValue || Nonce == Guid.Empty) throw new InvalidOperationException();
        Step = OtpStep.AcceptTerms;
        Digest = proofDigest;
        Attempts = 0;
        Deadline = now.AddMinutes(5);
    }

    public void Close() { Digest = []; Step = OtpStep.Closed; }
}
