using FoxyModa.Identity.Domain;

namespace FoxyModa.Identity.Application;

// Only trusted server-side data: authenticated account, resource owner and current grants.
public sealed record OrganizationGrant(long OrganizationId, string RoleCode, string Permission);

public static class OrganizationAccess
{
    public static bool Allows(UserAccount account, long resourceOrganizationId,
        string requiredPermission, IEnumerable<OrganizationGrant> grants)
    {
        if (!account.IsActive || resourceOrganizationId <= 0 || string.IsNullOrWhiteSpace(requiredPermission))
            return false;
        var member = account.Memberships.SingleOrDefault(m => m.OrganizationId == resourceOrganizationId);
        return member != null && grants.Any(g => g.OrganizationId == resourceOrganizationId
            && g.Permission == requiredPermission && member.Roles.Any(r => r.Code == g.RoleCode));
    }
}
