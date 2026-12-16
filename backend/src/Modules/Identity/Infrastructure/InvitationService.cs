using System.Data;
using FoxyModa.Identity.Application;
using FoxyModa.Identity.Domain;
using Microsoft.EntityFrameworkCore;

namespace FoxyModa.Identity.Infrastructure;

// Implemented by the server policy provider, not by an API input DTO. AssignableRoles must
// cover the precise scopes in grants. A missing provider means invitations are not enabled.
public interface IInvitationPolicy
{
    Task<DelegationScope> ResolveAsync(IdentityDbContext db, Guid actor, long organizationId,
        IReadOnlyList<RolePermission> grants, CancellationToken ct);
}

public sealed class InvitationService(DbContextOptions<IdentityDbContext> options, IInvitationPolicy policy, TimeProvider clock)
{
    private async Task Authorize(IdentityDbContext db, MembershipInvitation invitation, CancellationToken ct)
    {
        var org = invitation.OrganizationId;
        var actor = invitation.InviterId;
        var requested = invitation.Roles.ToArray();
        if (!await db.Set<UserAccount>().AnyAsync(a => a.PublicId == actor && a.IsActive &&
                a.Memberships.Any(m => m.OrganizationId == org), ct) ||
            await db.Set<OrganizationRole>().CountAsync(r => r.OrganizationId == org && requested.Contains(r.Code), ct) != requested.Length)
            throw new UnauthorizedAccessException();
        var grants = await db.Set<RolePermission>().AsNoTracking()
            .Where(p => p.OrganizationId == org && requested.Contains(p.RoleCode)).ToListAsync(ct);
        var authority = await policy.ResolveAsync(db, actor, org, grants.AsReadOnly(), ct);
        authority.RequireAllowed(invitation);
        var codes = grants.Select(g => g.PermissionCode).Distinct().ToArray();
        if (codes.Length != 0 && (!authority.CanDefineRole(codes) ||
            await db.Set<Permission>().CountAsync(p => p.Delegable && codes.Contains(p.Code), ct) != codes.Length))
            throw new UnauthorizedAccessException();
    }

    public async Task<Guid> IssueAsync(Guid actor, long org, ContactKind kind, string recipient, IEnumerable<string> roles,
        DateTimeOffset expiresAt, CancellationToken ct = default)
    {
        var invitation = MembershipInvitation.Issue(org, actor, kind, recipient, roles, expiresAt, clock);
        await using var db = new IdentityDbContext(options);
        await using var tx = await db.Database.BeginTransactionAsync(IsolationLevel.Serializable, ct);
        await Authorize(db, invitation, ct);
        db.Add(invitation);
        await db.SaveChangesAsync(ct);
        await tx.CommitAsync(ct);
        return invitation.PublicId;
    }

    public async Task RespondAsync(Guid respondent, Guid invitationId, bool accept, CancellationToken ct = default)
    {
        await using var db = new IdentityDbContext(options);
        await using var tx = await db.Database.BeginTransactionAsync(IsolationLevel.Serializable, ct);
        var invitation = await db.Set<MembershipInvitation>().SingleAsync(i => i.PublicId == invitationId, ct);
        var account = await db.Set<UserAccount>().Include(a => a.Contacts).Include(a => a.Memberships)
            .AsSplitQuery().SingleAsync(a => a.PublicId == respondent, ct);
        if (accept) await Authorize(db, invitation, ct);
        invitation.Respond(account, accept, clock);
        await db.SaveChangesAsync(ct);
        await tx.CommitAsync(ct);
    }
}
