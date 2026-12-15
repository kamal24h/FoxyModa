using FoxyModa.SharedKernel;

namespace FoxyModa.Identity.Domain;

public sealed class AccountStatusChange : Entity
{
    internal AccountStatusChange(Guid actorPublicId, bool wasActive, bool isActive, long accountVersion)
    {
        ActorPublicId = actorPublicId;
        WasActive = wasActive;
        IsActive = isActive;
        AccountVersion = accountVersion;
    }

    public Guid ActorPublicId { get; private set; }
    public bool WasActive { get; private set; }
    public bool IsActive { get; private set; }
    public long AccountVersion { get; private set; }
}
