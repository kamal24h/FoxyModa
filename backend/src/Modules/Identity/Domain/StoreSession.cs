using FoxyModa.SharedKernel;

namespace FoxyModa.Identity.Domain;

// The public id is a reference inside a protected cookie, not a bearer token.
public sealed class StoreSession : Entity
{
    private StoreSession() { }
    public static readonly TimeSpan Lifetime = TimeSpan.FromMinutes(20);
    public StoreSession(Guid account, long version, DateTimeOffset now)
    {
        Account = account;
        AccountVersion = version;
        ExpiresAt = now.Add(Lifetime);
    }
    public Guid Account { get; private set; }
    public long AccountVersion { get; private set; }
    public DateTimeOffset ExpiresAt { get; private set; }
}
