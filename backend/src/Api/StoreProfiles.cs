using System.Security.Claims;
using FoxyModa.Identity.Domain;
using FoxyModa.Identity.Infrastructure;
using Microsoft.EntityFrameworkCore;
using Npgsql;

internal static class StoreProfiles
{
    internal record Change(string Label, string Revision, bool IsSelf = false);
    private static Guid Owner(ClaimsPrincipal user) => Guid.Parse(user.FindFirstValue(ClaimTypes.NameIdentifier)!);
    private static string Revision(UserAccount account) => $"{account.PublicId:N}:{account.Version}";
    private static object Snapshot(UserAccount account) => new
    {
        revision = Revision(account),
        profiles = account.Profiles.OrderByDescending(p => p.IsSelf).ThenBy(p => p.Id)
            .Select(p => new { id = p.PublicId, p.Label, p.IsSelf }).ToArray(),
        contacts = account.Contacts.OrderBy(c => c.Kind).ThenByDescending(c => c.IsPrimary)
            .Select(c => new { kind = c.Kind.ToString(), value = c.NormalizedValue, c.IsPrimary, c.VerifiedAt }).ToArray()
    };

    private static Task<UserAccount?> Load(IdentityDbContext db, Guid owner, CancellationToken ct) =>
        db.Set<UserAccount>().Include(a => a.Contacts).Include(a => a.Profiles).AsSingleQuery()
            .SingleOrDefaultAsync(a => a.PublicId == owner && a.IsActive && a.Kind == AccountKind.Personal, ct);

    public static void MapStoreProfiles(this RouteGroupBuilder auth)
    {
        var group = auth.MapGroup("/me/profiles").RequireAuthorization();
        group.MapGet("", async Task<IResult> (ClaimsPrincipal user, IdentityDbContext db, CancellationToken ct) =>
            await Load(db, Owner(user), ct) is { } account ? Results.Ok(Snapshot(account)) : Results.Unauthorized());
        group.MapPost("", (Change body, ClaimsPrincipal user, IdentityDbContext db, CancellationToken ct) =>
            Save(null, body, Owner(user), db, ct));
        group.MapPut("/{id:guid}/label", (Guid id, Change body, ClaimsPrincipal user, IdentityDbContext db, CancellationToken ct) =>
            Save(id, body, Owner(user), db, ct));
    }

    private static async Task<IResult> Save(Guid? id, Change body, Guid owner, IdentityDbContext db, CancellationToken ct)
    {
        var account = await Load(db, owner, ct);
        if (account is null) return Results.Unauthorized();
        if (Revision(account) != body.Revision) return Results.Conflict();
        var previous = account.Version;
        try
        {
            if (id is Guid key)
            {
                if (!account.Profiles.Any(p => p.PublicId == key)) return Results.NotFound();
                account.RenameProfile(key, body.Label);
            }
            else
            {
                if (body.IsSelf && account.Profiles.Any(p => p.IsSelf)) return Results.Conflict();
                account.AddProfile(body.Label, body.IsSelf);
            }
        }
        catch (ArgumentException) { return Results.BadRequest(); }

        await using var tx = await db.Database.BeginTransactionAsync(ct);
        try
        {
            await db.SaveChangesAsync(ct);
            // Profile-only edits advance the aggregate version, not the login lifetime.
            // Never carry over sessions invalidated by earlier account changes.
            await db.Set<StoreSession>().Where(s => s.Account == owner && s.AccountVersion == previous
                && s.ExpiresAt > DateTimeOffset.UtcNow)
                .ExecuteUpdateAsync(set => set.SetProperty(s => s.AccountVersion, account.Version), ct);
            await tx.CommitAsync(ct);
            return Results.Ok(Snapshot(account));
        }
        catch (DbUpdateConcurrencyException) { return Results.Conflict(); }
        catch (DbUpdateException e) when (e.InnerException is PostgresException
            { SqlState: PostgresErrorCodes.UniqueViolation, ConstraintName: "IX_wearer_profiles_user_id" })
        { return Results.Conflict(); }
    }
}
