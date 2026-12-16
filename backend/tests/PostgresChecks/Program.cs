using FoxyModa.Identity.Application;
using FoxyModa.Identity.Domain;
using FoxyModa.Identity.Infrastructure;
using Microsoft.EntityFrameworkCore;
using Npgsql;

var connection = Environment.GetEnvironmentVariable("FOXYMODA_TEST_POSTGRES")
    ?? throw new InvalidOperationException("Set FOXYMODA_TEST_POSTGRES for a disposable PostgreSQL server.");
var config = new NpgsqlConnectionStringBuilder(connection) { Pooling = false, Database = "postgres" };
await using var admin = new NpgsqlConnection(config.ConnectionString);
await admin.OpenAsync();
var database = "foxymoda_test_" + Guid.NewGuid().ToString("N");
Console.WriteLine($"PostgreSQL {admin.ServerVersion}: {database}");
config.Database = database;
var builder = new DbContextOptionsBuilder<IdentityDbContext>();
IdentityDatabase.Configure(builder, config.ConnectionString);
IdentityDbContext Open() => new(builder.Options);
int passed = 0;
void Check(bool result, string label)
{
    if (!result) throw new Exception(label);
    Console.WriteLine("PASS: " + label);
    passed++;
}
async Task RejectStale(IdentityDbContext db, string label)
{
    try { await db.SaveChangesAsync(); }
    catch (DbUpdateConcurrencyException) { Check(true, label); return; }
    throw new Exception(label);
}
await using var create = new NpgsqlCommand($"CREATE DATABASE {database}", admin);
await create.ExecuteNonQueryAsync();
try
{
    var clock = TimeProvider.System;
    var actor = Guid.CreateVersion7();
    const string mobile = "09121234567";
    var user = UserAccount.RegisterAfterVerification(mobile, "v1");
    var invite = MembershipInvitation.Issue(42, actor, ContactKind.Mobile, mobile,
        ["sales", "operator"], clock.GetUtcNow().AddHours(1), clock);
    await using (var db = Open())
    {
        Check(!await IdentityDatabase.IsReadyAsync(db, default), "empty database is not ready");
        await db.Database.MigrateAsync();
        Check(await IdentityDatabase.IsReadyAsync(db, default), "migrated database is ready");
        await db.Database.MigrateAsync();
        Check((await db.Database.GetAppliedMigrationsAsync()).Contains("20261215122132_InitialIdentity")
            && !(await db.Database.GetPendingMigrationsAsync()).Any(), "migration and repeat application");
        Check(!db.Database.HasPendingModelChanges(), "model snapshot matches");
        db.AddRange(user, invite, new OrganizationRole(42, "sales"), new OrganizationRole(42, "operator"));
        await db.SaveChangesAsync();
        Check(user.Id > 0 && invite.Id > 0, "generated keys");
    }
    await using (var db = Open())
    {
        db.Add(UserAccount.RegisterAfterVerification("+989121234567", "v1"));
        bool duplicate = false;
        try { await db.SaveChangesAsync(); }
        catch (DbUpdateException e) when (e.InnerException is PostgresException
            { SqlState: "23505", ConstraintName: "IX_user_contacts_kind_normalized_value" }) { duplicate = true; }
        Check(duplicate, "unique normalized contact");
    }
    await using (var first = Open())
    await using (var stale = Open())
    {
        var account = await first.Set<UserAccount>().SingleAsync();
        var other = await stale.Set<UserAccount>().SingleAsync();
        Check(account.PublicId == user.PublicId, "duplicate registration rolled back");
        account.AddProfile("خودم", true);
        other.SetActive(false, actor);
        await first.SaveChangesAsync();
        await RejectStale(stale, "stale account update rejected");
    }
    await using (var first = Open())
    await using (var stale = Open())
    {
        var request = await first.Set<MembershipInvitation>().SingleAsync();
        var old = await stale.Set<MembershipInvitation>().SingleAsync();
        var account = await stale.Set<UserAccount>().Include(u => u.Contacts).Include(u => u.Memberships).SingleAsync();
        Check(account.IsActive && !await first.Set<AccountStatusChange>().AnyAsync(), "status history rolled back");
        Check(request.Roles.SequenceEqual(["sales", "operator"]), "invitation role array round trip");
        request.Cancel(clock);
        old.Respond(account, true, clock);
        await first.SaveChangesAsync();
        await RejectStale(stale, "accept after concurrent cancellation rejected");
    }
    await using (var db = Open())
    {
        Check((await db.Set<MembershipInvitation>().SingleAsync()).State == InvitationState.Cancelled
            && !await db.Set<OrganizationMembership>().AnyAsync() && !await db.Set<RoleAssignment>().AnyAsync()
            && (await db.Set<UserAccount>().SingleAsync()).Version == 2, "no partial membership, roles or version change");
        db.Add(MembershipInvitation.Issue(42, actor, ContactKind.Mobile, mobile, ["sales", "operator"],
            clock.GetUtcNow().AddHours(1), clock));
        await db.SaveChangesAsync();
    }
    await using (var db = Open())
    {
        var request = await db.Set<MembershipInvitation>().SingleAsync(i => i.State == InvitationState.Pending);
        var account = await db.Set<UserAccount>().Include(u => u.Contacts).Include(u => u.Memberships).SingleAsync();
        request.Respond(account, true, clock);
        await db.SaveChangesAsync();
    }
    await using (var db = Open())
    {
        var member = await db.Set<OrganizationMembership>().Include(m => m.Roles).SingleAsync();
        Check(member.OrganizationId == 42 && member.Roles.Select(r => r.Code).ToHashSet().SetEquals(["sales", "operator"])
            && await db.Set<MembershipInvitation>().AnyAsync(i => i.State == InvitationState.Accepted && i.RespondentId == user.PublicId),
            "acceptance, membership and roles persisted");
    }
    await AuthorizationChecks.Run(builder.Options, user.PublicId, Check);
    await MobileChecks.Run(builder.Options, Check);
}
finally
{
    await using var drop = new NpgsqlCommand($"DROP DATABASE {database}", admin);
    await drop.ExecuteNonQueryAsync();
}
Console.WriteLine($"{passed} PostgreSQL checks passed; temporary database removed.");
