using FoxyModa.Identity.Domain;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;

namespace FoxyModa.Identity.Infrastructure;

public sealed class AccountMapping : IEntityTypeConfiguration<UserAccount>
{
    public void Configure(EntityTypeBuilder<UserAccount> b)
    {
        b.Property(x => x.Kind).HasColumnName("kind").HasConversion<short>();
        b.Property(x => x.TermsVersion).HasColumnName("terms_version").HasMaxLength(64);
        b.Property(x => x.TermsAcceptedAt).HasColumnName("terms_accepted_at");
        b.Property(x => x.PersonId).HasColumnName("person_id");
        b.HasOne(x => x.Person).WithMany().HasForeignKey(x => x.PersonId).OnDelete(DeleteBehavior.Restrict);
        b.HasIndex(x => x.PersonId).IsUnique().HasFilter("kind = 1 AND person_id IS NOT NULL");
        b.HasMany(x => x.Contacts).WithOne().HasForeignKey("user_id").IsRequired().OnDelete(DeleteBehavior.Restrict);
        b.ToTable("user_accounts", t => t.HasCheckConstraint("ck_account_type",
            "(kind = 1 AND terms_version IS NOT NULL AND terms_accepted_at IS NOT NULL) OR (kind = 2 AND person_id IS NOT NULL)"));
    }
}

public sealed class ContactMapping : IEntityTypeConfiguration<UserContact>
{
    public void Configure(EntityTypeBuilder<UserContact> b)
    {
        b.Property<long>("user_id");
        b.Property(x => x.Kind).HasColumnName("kind").HasConversion<short>();
        b.Property(x => x.NormalizedValue).HasColumnName("normalized_value").HasMaxLength(254);
        b.Property(x => x.IsPrimary).HasColumnName("is_primary");
        b.Property(x => x.VerifiedAt).HasColumnName("verified_at");
        b.HasIndex(x => new { x.Kind, x.NormalizedValue }).IsUnique();
        b.HasIndex("user_id", nameof(UserContact.Kind)).HasDatabaseName("ux_primary_contact").IsUnique().HasFilter("is_primary");
        b.ToTable("user_contacts", t => t.HasCheckConstraint("ck_contact_value", "kind IN (1,2) AND length(normalized_value) > 0"));
    }
}

public sealed class InvitationMapping : IEntityTypeConfiguration<MembershipInvitation>
{
    public void Configure(EntityTypeBuilder<MembershipInvitation> b)
    {
        b.Property(x => x.OrganizationId).HasColumnName("organization_id");
        b.Property(x => x.InviterId).HasColumnName("inviter_id");
        b.Property(x => x.Kind).HasColumnName("kind").HasConversion<short>();
        b.Property(x => x.Recipient).HasColumnName("recipient").HasMaxLength(254);
        b.Property(x => x.ExpiresAt).HasColumnName("expires_at");
        b.Property(x => x.State).HasColumnName("state").HasConversion<short>();
        b.Property(x => x.RespondentId).HasColumnName("respondent_id");
        b.Ignore(x => x.Roles);
        b.Property<string[]>("_roles").HasColumnName("roles").HasColumnType("text[]").IsRequired();
        b.HasIndex(x => new { x.OrganizationId, x.State, x.ExpiresAt });
        b.ToTable("membership_invitations", t => t.HasCheckConstraint("ck_invitation",
            "organization_id > 0 AND cardinality(roles) > 0 AND kind IN (1,2) AND state IN (1,2,3,4) AND ((state IN (2,3)) = (respondent_id IS NOT NULL))"));
    }
}
