using FoxyModa.Identity.Domain;
using FoxyModa.SharedKernel;
using Microsoft.EntityFrameworkCore.Metadata.Builders;
using Microsoft.EntityFrameworkCore;

namespace FoxyModa.Identity.Infrastructure;

public sealed partial class IdentityDbContext(DbContextOptions<IdentityDbContext> options) : DbContext(options)
{
    protected override void OnModelCreating(ModelBuilder modelBuilder)
    {
        modelBuilder.HasDefaultSchema("identity");
        modelBuilder.ApplyConfigurationsFromAssembly(typeof(IdentityDbContext).Assembly);
        var sessions = Map<StoreSession>(modelBuilder, "store_sessions");
        sessions.Property(x => x.Account).HasColumnName("account_public_id");
        sessions.Property(x => x.AccountVersion).HasColumnName("account_version");
        sessions.Property(x => x.ExpiresAt).HasColumnName("expires_at");
        sessions.HasIndex(x => x.ExpiresAt);
        var otp = Map<MobileChallenge>(modelBuilder, "mobile_challenges");
        otp.Property(x => x.MobileKey).HasColumnName("mobile_key").HasMaxLength(64);
        otp.HasIndex(x => x.MobileKey).IsUnique();
        otp.Property(x => x.Step).HasColumnName("step");
        otp.Property(x => x.Account).HasColumnName("account_public_id");
        otp.Property(x => x.Nonce).HasColumnName("nonce");
        otp.Property(x => x.Digest).HasColumnName("digest");
        otp.Property(x => x.Sends).HasColumnName("sends");
        otp.Property(x => x.WindowStart).HasColumnName("window_start");
        otp.HasIndex(x => x.WindowStart);
        otp.Property(x => x.NextSend).HasColumnName("next_send");
        otp.Property(x => x.Deadline).HasColumnName("deadline");
        otp.Property(x => x.Attempts).HasColumnName("attempts");
        var users = Map<UserAccount>(modelBuilder, "user_accounts");
        var persons = Map<Person>(modelBuilder, "persons");
        persons.Property(p => p.IdentityFingerprint).HasColumnName("identity_fingerprint").HasMaxLength(64).IsRequired();
        persons.HasIndex(p => p.IdentityFingerprint).IsUnique();
        Map<UserContact>(modelBuilder, "user_contacts");
        var invitations = Map<MembershipInvitation>(modelBuilder, "membership_invitations");
        Versioned(invitations);
        var profiles = Map<WearerProfile>(modelBuilder, "wearer_profiles");
        var memberships = Map<OrganizationMembership>(modelBuilder, "organization_memberships");
        var assignments = Map<RoleAssignment>(modelBuilder, "role_assignments");

        var history = Map<AccountStatusChange>(modelBuilder, "account_status_changes");
        Versioned(users);
        Versioned(memberships);
        users.Property(x => x.IsActive).HasColumnName("is_active");
        users.HasMany(x => x.StatusChanges).WithOne().HasForeignKey("user_id").IsRequired().OnDelete(DeleteBehavior.Restrict);
        history.Property(x => x.ActorPublicId).HasColumnName("actor_public_id");
        history.Property(x => x.WasActive).HasColumnName("was_active");
        history.Property(x => x.IsActive).HasColumnName("is_active");
        history.Property(x => x.AccountVersion).HasColumnName("account_version");
        history.HasIndex("user_id", nameof(AccountStatusChange.AccountVersion)).IsUnique();

        users.HasMany(x => x.Profiles).WithOne().HasForeignKey("user_id").IsRequired().OnDelete(DeleteBehavior.Restrict);
        profiles.Property(x => x.Label).HasColumnName("label").HasMaxLength(120);
        profiles.Property(x => x.IsSelf).HasColumnName("is_self");
        profiles.HasIndex("user_id").IsUnique().HasFilter("is_self = TRUE");

        users.HasMany(x => x.Memberships).WithOne().HasForeignKey("user_id").IsRequired().OnDelete(DeleteBehavior.Restrict);
        memberships.Property(x => x.OrganizationId).HasColumnName("organization_id");
        memberships.HasIndex("user_id", nameof(OrganizationMembership.OrganizationId)).IsUnique();
        ConfigureAuthorization(modelBuilder, memberships, assignments);
        assignments.Property(x => x.Code).HasColumnName("code").HasMaxLength(64);
        assignments.HasIndex("membership_id", nameof(RoleAssignment.Code)).IsUnique();
    }

    private static void Versioned<T>(EntityTypeBuilder<T> builder) where T : VersionedEntity
    {
        builder.Property(x => x.Version).HasColumnName("version").IsConcurrencyToken();
        builder.Property(x => x.UpdatedAt).HasColumnName("updated_at").HasColumnType("timestamptz");
    }

    private void ValidateHistory()
    {
        if (ChangeTracker.Entries<UserContact>().Any(e => e.State is EntityState.Modified or EntityState.Deleted)
            || ChangeTracker.Entries<UserAccount>().Any(e => e.State == EntityState.Deleted)
            || ChangeTracker.Entries<AccountStatusChange>().Any(e => e.State is EntityState.Modified or EntityState.Deleted))
            throw new InvalidOperationException("Deactivate accounts and preserve status history.");
    }

    public override int SaveChanges(bool acceptAllChangesOnSuccess)
    {
        ValidateHistory();
        return base.SaveChanges(acceptAllChangesOnSuccess);
    }

    public override Task<int> SaveChangesAsync(bool acceptAllChangesOnSuccess, CancellationToken cancellationToken = default)
    {
        ValidateHistory();
        return base.SaveChangesAsync(acceptAllChangesOnSuccess, cancellationToken);
    }

    private static EntityTypeBuilder<T> Map<T>(ModelBuilder model, string table) where T : Entity
    {
        var entity = model.Entity<T>();
        entity.ToTable(table);
        entity.HasKey(x => x.Id);
        entity.Property(x => x.Id).HasColumnName("id").UseIdentityByDefaultColumn();
        entity.Property(x => x.PublicId).HasColumnName("public_id").ValueGeneratedNever();
        entity.HasIndex(x => x.PublicId).IsUnique();
        entity.Property(x => x.CreatedAt).HasColumnName("created_at").HasColumnType("timestamptz");
        return entity;
    }
}
