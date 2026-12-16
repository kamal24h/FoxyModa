using FoxyModa.Identity.Application;
using FoxyModa.Identity.Domain;
using Microsoft.EntityFrameworkCore;

namespace FoxyModa.Identity.Infrastructure;

public sealed class OrganizationAuthorization(IdentityDbContext db, TimeProvider clock)
{
    public async Task<bool> AllowsAsync(Guid actor, ResourceFacts target, string permission, CancellationToken ct = default)
    {
        if (actor == Guid.Empty || target.OrganizationId <= 0 || string.IsNullOrWhiteSpace(permission)) return false;
        // One statement: a consistent snapshot even when policy changes concurrently.
        var query = from account in db.Set<UserAccount>().AsNoTracking()
                    where account.PublicId == actor && account.IsActive
                    from m in account.Memberships
                    where m.OrganizationId == target.OrganizationId
                       && db.Set<Permission>().Any(p => p.Code == permission && p.Delegable)
                    select new
                    {
                        Grants = db.Set<RolePermission>().Where(p => p.OrganizationId == m.OrganizationId
                            && p.PermissionCode == permission && m.Roles.Any(r => r.Code == p.RoleCode))
                            .Select(p => p.Scope).ToList(),
                        Rules = db.Set<PermissionOverride>().Where(x => x.MembershipId == m.Id && x.PermissionCode == permission)
                            .Select(x => new AccessRule(x.Scope, x.Effect, x.ValidFrom, x.ValidUntil)).ToList()
                    };
        var policy = await query.AsSingleQuery().SingleOrDefaultAsync(ct);
        return policy != null && OrganizationAccess.Evaluate(actor, target, policy.Grants, policy.Rules, clock.GetUtcNow());
    }
}
