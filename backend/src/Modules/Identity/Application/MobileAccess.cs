namespace FoxyModa.Identity.Application;

public interface IMobileDelivery
{
    Task SendAsync(string mobile, string code, CancellationToken cancellation);
}

public enum AccessState { Sent, Throttled, Invalid, Unavailable, Consent, SignedIn }
public sealed record AccessResult(AccessState State, Guid Id = default, string? Proof = null, long Version = 0, Guid SessionId = default);
public sealed record OtpSettings(byte[] Key, string TermsVersion, string TermsText);
