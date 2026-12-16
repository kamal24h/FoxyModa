using FoxyModa.Identity.Domain;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;

namespace FoxyModa.Identity.Infrastructure;

public sealed partial class IdentityDbContext
{
    private static void ConfigureAuthorization(ModelBuilder model, EntityTypeBuilder<OrganizationMembership> members,
        EntityTypeBuilder<RoleAssignment> assignments)
    {
        var roles = Map<OrganizationRole>(model, "roles");
        roles.Property(x => x.OrganizationId).HasColumnName("organization_id");
        roles.Property(x => x.Code).HasColumnName("code").HasMaxLength(64);
        roles.HasAlternateKey(x => new { x.OrganizationId, x.Code });
        roles.ToTable(t => t.HasCheckConstraint("ck_role", "organization_id > 0 AND btrim(code) <> ''"));
        assignments.Property(x => x.OrganizationId).HasColumnName("organization_id");
        assignments.Property<long>("membership_id");
        members.HasMany(x => x.Roles).WithOne().HasPrincipalKey(m => new { m.Id, m.OrganizationId })
            .HasForeignKey("membership_id", nameof(RoleAssignment.OrganizationId)).IsRequired();
        assignments.HasOne<OrganizationRole>().WithMany().HasPrincipalKey(x => new { x.OrganizationId, x.Code })
            .HasForeignKey(x => new { x.OrganizationId, x.Code }).OnDelete(DeleteBehavior.Restrict);

        var permissions = Map<Permission>(model, "permissions");
        permissions.Property(x => x.Code).HasColumnName("code").HasMaxLength(128);
        permissions.Property(x => x.Delegable).HasColumnName("delegable");
        permissions.ToTable(t => t.HasCheckConstraint("ck_permission", "btrim(code) <> ''"));
        var scopes = Map<PermissionScope>(model, "permission_scopes");
        scopes.Property(x => x.PermissionCode).HasColumnName("permission_code").HasMaxLength(128);
        scopes.Property(x => x.Scope).HasColumnName("scope").HasConversion<short>();
        scopes.ToTable(t => t.HasCheckConstraint("ck_scope", "scope IN (1,2,3)"));
        permissions.HasMany(x => x.Scopes).WithOne().HasPrincipalKey(p => p.Code)
            .HasForeignKey(s => s.PermissionCode).OnDelete(DeleteBehavior.Restrict);

        var links = Map<RolePermission>(model, "role_permissions");
        links.Property(x => x.OrganizationId).HasColumnName("organization_id");
        links.Property(x => x.RoleCode).HasColumnName("role_code").HasMaxLength(64);
        links.Property(x => x.PermissionCode).HasColumnName("permission_code").HasMaxLength(128);
        links.Property(x => x.Scope).HasColumnName("scope").HasConversion<short>();
        links.HasIndex(x => new { x.OrganizationId, x.RoleCode, x.PermissionCode, x.Scope }).IsUnique();
        links.HasOne<OrganizationRole>().WithMany().HasPrincipalKey(x => new { x.OrganizationId, x.Code })
            .HasForeignKey(x => new { x.OrganizationId, x.RoleCode }).OnDelete(DeleteBehavior.Restrict);
        links.HasOne<PermissionScope>().WithMany().HasPrincipalKey(x => new { x.PermissionCode, x.Scope })
            .HasForeignKey(x => new { x.PermissionCode, x.Scope }).OnDelete(DeleteBehavior.Restrict);

        var rules = Map<PermissionOverride>(model, "permission_overrides");
        rules.Property(x => x.MembershipId).HasColumnName("membership_id");
        rules.Property(x => x.PermissionCode).HasColumnName("permission_code").HasMaxLength(128);
        rules.Property(x => x.Scope).HasColumnName("scope").HasConversion<short>();
        rules.Property(x => x.Effect).HasColumnName("effect").HasConversion<short>();
        rules.Property(x => x.ValidFrom).HasColumnName("valid_from");
        rules.Property(x => x.ValidUntil).HasColumnName("valid_until");
        rules.Property(x => x.Reason).HasColumnName("reason").HasMaxLength(500);
        rules.Property(x => x.GrantedBy).HasColumnName("granted_by");
        rules.Property(x => x.ApprovedBy).HasColumnName("approved_by");
        rules.HasOne<OrganizationMembership>().WithMany().HasForeignKey(x => x.MembershipId).OnDelete(DeleteBehavior.Restrict);
        rules.HasOne<PermissionScope>().WithMany().HasPrincipalKey(x => new { x.PermissionCode, x.Scope })
            .HasForeignKey(x => new { x.PermissionCode, x.Scope }).OnDelete(DeleteBehavior.Restrict);
        rules.HasIndex(x => new { x.MembershipId, x.PermissionCode, x.ValidUntil });
        rules.ToTable(t => t.HasCheckConstraint("ck_override", "effect IN (1,2) AND valid_from < valid_until AND btrim(reason) <> '' " +
            "AND granted_by <> '00000000-0000-0000-0000-000000000000' AND approved_by <> '00000000-0000-0000-0000-000000000000'"));
    }
}
