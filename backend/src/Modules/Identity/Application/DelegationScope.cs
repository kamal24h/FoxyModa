using FoxyModa.Identity.Domain;

namespace FoxyModa.Identity.Application;

// Recompute from authoritative platform policy and inviter rights, never request data.
public sealed record DelegationScope(long OrganizationId, Guid ActorId, IReadOnlySet<string> AssignableRoles,
    IReadOnlySet<string> DelegablePermissions, IReadOnlySet<string> PlatformPermissions)
{
    public bool CanDefineRole(IEnumerable<string> requested)
    {
        var permissions = requested.ToArray();
        return permissions.Length > 0 && permissions.All(p => PlatformPermissions.Contains(p) && DelegablePermissions.Contains(p));
    }

    public void RequireAllowed(MembershipInvitation invitation)
    {
        if (invitation.OrganizationId != OrganizationId || invitation.InviterId != ActorId
            || !invitation.Roles.All(AssignableRoles.Contains)) throw new UnauthorizedAccessException();
    }
}
