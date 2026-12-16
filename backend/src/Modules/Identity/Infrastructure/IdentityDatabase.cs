using Microsoft.EntityFrameworkCore;

namespace FoxyModa.Identity.Infrastructure;

public static class IdentityDatabase
{
    public static void Configure(DbContextOptionsBuilder options, string connectionString) =>
        options.UseNpgsql(connectionString,
            db => db.MigrationsHistoryTable("__EFMigrationsHistory", "identity"));

    // Read only: the deployment process owns migrations, not the readiness probe.
    public static async Task<bool> IsReadyAsync(IdentityDbContext context, CancellationToken token)
    {
        var database = context.Database;
        if (!database.GetMigrations().Any()) return false;
        return !(await database.GetPendingMigrationsAsync(token)).Any();
    }
}
