using FoxyModa.Identity.Application;
using FoxyModa.Identity.Domain;
using FoxyModa.Identity.Infrastructure;
using Microsoft.EntityFrameworkCore;
using Npgsql;

internal static class AuthorizationChecks
{
    private sealed class TestPolicy : IInvitationPolicy
    {
        public bool Enabled { get; set; } = true;
        public Task<DelegationScope> ResolveAsync(IdentityDbContext db, Guid actor, long organizationId,
            IReadOnlyList<RolePermission> grants, CancellationToken ct)
        {
            var roles = new HashSet<string>();
            if (Enabled && grants.All(g => g.Scope == AccessScope.Own)) roles.Add("sales");
            var permissions = new HashSet<string> { "orders.view" };
            return Task.FromResult(new DelegationScope(organizationId, actor, roles, permissions, permissions));
        }
    }

    public static async Task Run(DbContextOptions<IdentityDbContext> options, Guid actor, Action<bool, string> check)
    {
        // Only called inside the disposable test database, before adding any permissions.
        await using var db = new IdentityDbContext(options);
        await db.Database.MigrateAsync("20261215122132_InitialIdentity");
        check(!await IdentityDatabase.IsReadyAsync(db, default), "pending upgrade is not ready");
        await db.Database.MigrateAsync();
        var roles = await db.Set<OrganizationRole>().ToListAsync();
        check(roles.Count == 2 && roles.All(r => r.PublicId.Version == 7 && r.OrganizationId == 42)
            && await db.Set<RoleAssignment>().CountAsync() == 2 && !await db.Set<RolePermission>().AnyAsync(),
            "6.5 assignments upgraded without granting permissions");
        var sales = roles.Single(r => r.Code == "sales");
        var member = await db.Set<OrganizationMembership>().SingleAsync();
        var view = new Permission("orders.view", true, AccessScope.Own);
        var edit = new Permission("orders.edit", true, AccessScope.Organization);
        var other = new OrganizationRole(43, "sales");
        const string mobile = "09123334455";
        var recipient = UserAccount.RegisterAfterVerification(mobile, "v1");
        db.AddRange(view, edit, other, recipient, new RolePermission(sales, view, AccessScope.Own),
            new RolePermission(other, edit, AccessScope.Organization));
        await db.SaveChangesAsync();
        var access = new OrganizationAuthorization(db, TimeProvider.System);
        var own = new ResourceFacts(42, actor);
        check(await access.AllowsAsync(actor, own, view.Code), "role grants own resource");
        check(!await access.AllowsAsync(actor, new ResourceFacts(42, recipient.PublicId), view.Code), "not another account's resource");
        check(!await access.AllowsAsync(actor, own, edit.Code), "same role code in another organization isolated");
        check(!await access.AllowsAsync(actor, new ResourceFacts(43), edit.Code), "membership required");
        check(!await access.AllowsAsync(actor, own, "unknown"), "unknown operation denied");
        var now = DateTimeOffset.UtcNow;
        PermissionOverride Rule(AccessEffect effect) => new(member, edit, AccessScope.Organization, effect,
            now.AddMinutes(-1), now.AddHours(1), "test", actor, recipient.PublicId);
        db.Add(Rule(AccessEffect.Allow));
        await db.SaveChangesAsync();
        check(await access.AllowsAsync(actor, own, edit.Code), "temporary membership override");
        db.Add(Rule(AccessEffect.Deny));
        await db.SaveChangesAsync();
        check(!await access.AllowsAsync(actor, own, edit.Code), "explicit deny beats allow");
        async Task RejectSql(FormattableString sql, string state, string label)
        {
            try { await db.Database.ExecuteSqlInterpolatedAsync(sql); }
            catch (PostgresException e) when (e.SqlState == state) { check(true, label); return; }
            throw new Exception(label);
        }
        await RejectSql($"UPDATE identity.role_assignments SET organization_id=43 WHERE code='sales'", "23503", "cross-organization assignment FK");
        await RejectSql($"UPDATE identity.role_permissions SET scope=1 WHERE permission_code='orders.view'", "23503", "unsupported scope FK");
        await RejectSql($"UPDATE identity.permission_overrides SET valid_until=valid_from", "23514", "invalid override window");
        var policy = new TestPolicy();
        var service = new InvitationService(options, policy, TimeProvider.System);
        Task<Guid> Invite(string role) => service.IssueAsync(actor, 42, ContactKind.Mobile, mobile, [role], now.AddHours(1));
        async Task Rejected(Func<Task> action, string label)
        {
            try { await action(); }
            catch (UnauthorizedAccessException) { check(true, label); return; }
            throw new Exception(label);
        }
        await Rejected(() => Invite("unknown"), "missing role blocked");
        await Rejected(() => Invite("operator"), "unassignable role blocked");
        var invitation = await Invite("sales");
        policy.Enabled = false;
        Task Accept() => service.RespondAsync(recipient.PublicId, invitation, true);
        await Rejected(Accept, "delegation rechecked at acceptance");
        check(await db.Set<OrganizationMembership>().CountAsync() == 1 && await db.Set<MembershipInvitation>()
            .AnyAsync(i => i.PublicId == invitation && i.State == InvitationState.Pending), "denial leaves invitation and membership intact");
        policy.Enabled = true;
        await Accept();
        check(await access.AllowsAsync(recipient.PublicId, new ResourceFacts(42, recipient.PublicId), view.Code), "accepted role is effective");
        await db.Set<Permission>().Where(p => p.Code == view.Code).ExecuteUpdateAsync(s => s.SetProperty(p => p.Delegable, false));
        check(!await access.AllowsAsync(actor, own, view.Code), "platform restriction blocks existing grants");
        await Rejected(() => Invite("sales"), "nondelegable permission blocks invitation");
        await db.Set<Permission>().Where(p => p.Code == view.Code).ExecuteUpdateAsync(s => s.SetProperty(p => p.Delegable, true));
        var account = await db.Set<UserAccount>().SingleAsync(a => a.PublicId == actor);
        account.SetActive(false, recipient.PublicId);
        await db.SaveChangesAsync();
        check(!await access.AllowsAsync(actor, own, view.Code), "inactive actor denied");
        await Rejected(() => Invite("sales"), "inactive inviter denied");
    }
}
