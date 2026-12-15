using System;
using Microsoft.EntityFrameworkCore.Migrations;
using Npgsql.EntityFrameworkCore.PostgreSQL.Metadata;

#nullable disable

namespace FoxyModa.Identity.Infrastructure.Migrations
{
    /// <inheritdoc />
    public partial class InitialIdentity : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.EnsureSchema(
                name: "identity");

            migrationBuilder.CreateTable(
                name: "membership_invitations",
                schema: "identity",
                columns: table => new
                {
                    id = table.Column<long>(type: "bigint", nullable: false)
                        .Annotation("Npgsql:ValueGenerationStrategy", NpgsqlValueGenerationStrategy.IdentityByDefaultColumn),
                    organization_id = table.Column<long>(type: "bigint", nullable: false),
                    inviter_id = table.Column<Guid>(type: "uuid", nullable: false),
                    kind = table.Column<short>(type: "smallint", nullable: false),
                    recipient = table.Column<string>(type: "character varying(254)", maxLength: 254, nullable: false),
                    state = table.Column<short>(type: "smallint", nullable: false),
                    expires_at = table.Column<DateTimeOffset>(type: "timestamp with time zone", nullable: false),
                    respondent_id = table.Column<Guid>(type: "uuid", nullable: true),
                    roles = table.Column<string[]>(type: "text[]", nullable: false),
                    public_id = table.Column<Guid>(type: "uuid", nullable: false),
                    created_at = table.Column<DateTimeOffset>(type: "timestamptz", nullable: false),
                    version = table.Column<long>(type: "bigint", nullable: false),
                    updated_at = table.Column<DateTimeOffset>(type: "timestamptz", nullable: true)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_membership_invitations", x => x.id);
                    table.CheckConstraint("ck_invitation", "organization_id > 0 AND cardinality(roles) > 0 AND kind IN (1,2) AND state IN (1,2,3,4) AND ((state IN (2,3)) = (respondent_id IS NOT NULL))");
                });

            migrationBuilder.CreateTable(
                name: "persons",
                schema: "identity",
                columns: table => new
                {
                    id = table.Column<long>(type: "bigint", nullable: false)
                        .Annotation("Npgsql:ValueGenerationStrategy", NpgsqlValueGenerationStrategy.IdentityByDefaultColumn),
                    identity_fingerprint = table.Column<string>(type: "character varying(64)", maxLength: 64, nullable: false),
                    public_id = table.Column<Guid>(type: "uuid", nullable: false),
                    created_at = table.Column<DateTimeOffset>(type: "timestamptz", nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_persons", x => x.id);
                });

            migrationBuilder.CreateTable(
                name: "user_accounts",
                schema: "identity",
                columns: table => new
                {
                    id = table.Column<long>(type: "bigint", nullable: false)
                        .Annotation("Npgsql:ValueGenerationStrategy", NpgsqlValueGenerationStrategy.IdentityByDefaultColumn),
                    kind = table.Column<short>(type: "smallint", nullable: false),
                    person_id = table.Column<long>(type: "bigint", nullable: true),
                    terms_accepted_at = table.Column<DateTimeOffset>(type: "timestamp with time zone", nullable: true),
                    terms_version = table.Column<string>(type: "character varying(64)", maxLength: 64, nullable: true),
                    is_active = table.Column<bool>(type: "boolean", nullable: false),
                    public_id = table.Column<Guid>(type: "uuid", nullable: false),
                    created_at = table.Column<DateTimeOffset>(type: "timestamptz", nullable: false),
                    version = table.Column<long>(type: "bigint", nullable: false),
                    updated_at = table.Column<DateTimeOffset>(type: "timestamptz", nullable: true)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_user_accounts", x => x.id);
                    table.CheckConstraint("ck_account_type", "(kind = 1 AND terms_version IS NOT NULL AND terms_accepted_at IS NOT NULL) OR (kind = 2 AND person_id IS NOT NULL)");
                    table.ForeignKey(
                        name: "FK_user_accounts_persons_person_id",
                        column: x => x.person_id,
                        principalSchema: "identity",
                        principalTable: "persons",
                        principalColumn: "id",
                        onDelete: ReferentialAction.Restrict);
                });

            migrationBuilder.CreateTable(
                name: "account_status_changes",
                schema: "identity",
                columns: table => new
                {
                    id = table.Column<long>(type: "bigint", nullable: false)
                        .Annotation("Npgsql:ValueGenerationStrategy", NpgsqlValueGenerationStrategy.IdentityByDefaultColumn),
                    actor_public_id = table.Column<Guid>(type: "uuid", nullable: false),
                    was_active = table.Column<bool>(type: "boolean", nullable: false),
                    is_active = table.Column<bool>(type: "boolean", nullable: false),
                    account_version = table.Column<long>(type: "bigint", nullable: false),
                    user_id = table.Column<long>(type: "bigint", nullable: false),
                    public_id = table.Column<Guid>(type: "uuid", nullable: false),
                    created_at = table.Column<DateTimeOffset>(type: "timestamptz", nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_account_status_changes", x => x.id);
                    table.ForeignKey(
                        name: "FK_account_status_changes_user_accounts_user_id",
                        column: x => x.user_id,
                        principalSchema: "identity",
                        principalTable: "user_accounts",
                        principalColumn: "id",
                        onDelete: ReferentialAction.Restrict);
                });

            migrationBuilder.CreateTable(
                name: "organization_memberships",
                schema: "identity",
                columns: table => new
                {
                    id = table.Column<long>(type: "bigint", nullable: false)
                        .Annotation("Npgsql:ValueGenerationStrategy", NpgsqlValueGenerationStrategy.IdentityByDefaultColumn),
                    organization_id = table.Column<long>(type: "bigint", nullable: false),
                    user_id = table.Column<long>(type: "bigint", nullable: false),
                    public_id = table.Column<Guid>(type: "uuid", nullable: false),
                    created_at = table.Column<DateTimeOffset>(type: "timestamptz", nullable: false),
                    version = table.Column<long>(type: "bigint", nullable: false),
                    updated_at = table.Column<DateTimeOffset>(type: "timestamptz", nullable: true)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_organization_memberships", x => x.id);
                    table.ForeignKey(
                        name: "FK_organization_memberships_user_accounts_user_id",
                        column: x => x.user_id,
                        principalSchema: "identity",
                        principalTable: "user_accounts",
                        principalColumn: "id",
                        onDelete: ReferentialAction.Restrict);
                });

            migrationBuilder.CreateTable(
                name: "user_contacts",
                schema: "identity",
                columns: table => new
                {
                    id = table.Column<long>(type: "bigint", nullable: false)
                        .Annotation("Npgsql:ValueGenerationStrategy", NpgsqlValueGenerationStrategy.IdentityByDefaultColumn),
                    kind = table.Column<short>(type: "smallint", nullable: false),
                    normalized_value = table.Column<string>(type: "character varying(254)", maxLength: 254, nullable: false),
                    is_primary = table.Column<bool>(type: "boolean", nullable: false),
                    verified_at = table.Column<DateTimeOffset>(type: "timestamp with time zone", nullable: false),
                    user_id = table.Column<long>(type: "bigint", nullable: false),
                    public_id = table.Column<Guid>(type: "uuid", nullable: false),
                    created_at = table.Column<DateTimeOffset>(type: "timestamptz", nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_user_contacts", x => x.id);
                    table.CheckConstraint("ck_contact_value", "kind IN (1,2) AND length(normalized_value) > 0");
                    table.ForeignKey(
                        name: "FK_user_contacts_user_accounts_user_id",
                        column: x => x.user_id,
                        principalSchema: "identity",
                        principalTable: "user_accounts",
                        principalColumn: "id",
                        onDelete: ReferentialAction.Restrict);
                });

            migrationBuilder.CreateTable(
                name: "wearer_profiles",
                schema: "identity",
                columns: table => new
                {
                    id = table.Column<long>(type: "bigint", nullable: false)
                        .Annotation("Npgsql:ValueGenerationStrategy", NpgsqlValueGenerationStrategy.IdentityByDefaultColumn),
                    label = table.Column<string>(type: "character varying(120)", maxLength: 120, nullable: false),
                    is_self = table.Column<bool>(type: "boolean", nullable: false),
                    user_id = table.Column<long>(type: "bigint", nullable: false),
                    public_id = table.Column<Guid>(type: "uuid", nullable: false),
                    created_at = table.Column<DateTimeOffset>(type: "timestamptz", nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_wearer_profiles", x => x.id);
                    table.ForeignKey(
                        name: "FK_wearer_profiles_user_accounts_user_id",
                        column: x => x.user_id,
                        principalSchema: "identity",
                        principalTable: "user_accounts",
                        principalColumn: "id",
                        onDelete: ReferentialAction.Restrict);
                });

            migrationBuilder.CreateTable(
                name: "role_assignments",
                schema: "identity",
                columns: table => new
                {
                    id = table.Column<long>(type: "bigint", nullable: false)
                        .Annotation("Npgsql:ValueGenerationStrategy", NpgsqlValueGenerationStrategy.IdentityByDefaultColumn),
                    code = table.Column<string>(type: "character varying(64)", maxLength: 64, nullable: false),
                    membership_id = table.Column<long>(type: "bigint", nullable: false),
                    public_id = table.Column<Guid>(type: "uuid", nullable: false),
                    created_at = table.Column<DateTimeOffset>(type: "timestamptz", nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_role_assignments", x => x.id);
                    table.ForeignKey(
                        name: "FK_role_assignments_organization_memberships_membership_id",
                        column: x => x.membership_id,
                        principalSchema: "identity",
                        principalTable: "organization_memberships",
                        principalColumn: "id",
                        onDelete: ReferentialAction.Cascade);
                });

            migrationBuilder.CreateIndex(
                name: "IX_account_status_changes_public_id",
                schema: "identity",
                table: "account_status_changes",
                column: "public_id",
                unique: true);

            migrationBuilder.CreateIndex(
                name: "IX_account_status_changes_user_id_account_version",
                schema: "identity",
                table: "account_status_changes",
                columns: new[] { "user_id", "account_version" },
                unique: true);

            migrationBuilder.CreateIndex(
                name: "IX_membership_invitations_organization_id_state_expires_at",
                schema: "identity",
                table: "membership_invitations",
                columns: new[] { "organization_id", "state", "expires_at" });

            migrationBuilder.CreateIndex(
                name: "IX_membership_invitations_public_id",
                schema: "identity",
                table: "membership_invitations",
                column: "public_id",
                unique: true);

            migrationBuilder.CreateIndex(
                name: "IX_organization_memberships_public_id",
                schema: "identity",
                table: "organization_memberships",
                column: "public_id",
                unique: true);

            migrationBuilder.CreateIndex(
                name: "IX_organization_memberships_user_id_organization_id",
                schema: "identity",
                table: "organization_memberships",
                columns: new[] { "user_id", "organization_id" },
                unique: true);

            migrationBuilder.CreateIndex(
                name: "IX_persons_identity_fingerprint",
                schema: "identity",
                table: "persons",
                column: "identity_fingerprint",
                unique: true);

            migrationBuilder.CreateIndex(
                name: "IX_persons_public_id",
                schema: "identity",
                table: "persons",
                column: "public_id",
                unique: true);

            migrationBuilder.CreateIndex(
                name: "IX_role_assignments_membership_id_code",
                schema: "identity",
                table: "role_assignments",
                columns: new[] { "membership_id", "code" },
                unique: true);

            migrationBuilder.CreateIndex(
                name: "IX_role_assignments_public_id",
                schema: "identity",
                table: "role_assignments",
                column: "public_id",
                unique: true);

            migrationBuilder.CreateIndex(
                name: "IX_user_accounts_person_id",
                schema: "identity",
                table: "user_accounts",
                column: "person_id",
                unique: true,
                filter: "kind = 1 AND person_id IS NOT NULL");

            migrationBuilder.CreateIndex(
                name: "IX_user_accounts_public_id",
                schema: "identity",
                table: "user_accounts",
                column: "public_id",
                unique: true);

            migrationBuilder.CreateIndex(
                name: "IX_user_contacts_kind_normalized_value",
                schema: "identity",
                table: "user_contacts",
                columns: new[] { "kind", "normalized_value" },
                unique: true);

            migrationBuilder.CreateIndex(
                name: "IX_user_contacts_public_id",
                schema: "identity",
                table: "user_contacts",
                column: "public_id",
                unique: true);

            migrationBuilder.CreateIndex(
                name: "ux_primary_contact",
                schema: "identity",
                table: "user_contacts",
                columns: new[] { "user_id", "kind" },
                unique: true,
                filter: "is_primary");

            migrationBuilder.CreateIndex(
                name: "IX_wearer_profiles_public_id",
                schema: "identity",
                table: "wearer_profiles",
                column: "public_id",
                unique: true);

            migrationBuilder.CreateIndex(
                name: "IX_wearer_profiles_user_id",
                schema: "identity",
                table: "wearer_profiles",
                column: "user_id",
                unique: true,
                filter: "is_self = TRUE");
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropTable(
                name: "account_status_changes",
                schema: "identity");

            migrationBuilder.DropTable(
                name: "membership_invitations",
                schema: "identity");

            migrationBuilder.DropTable(
                name: "role_assignments",
                schema: "identity");

            migrationBuilder.DropTable(
                name: "user_contacts",
                schema: "identity");

            migrationBuilder.DropTable(
                name: "wearer_profiles",
                schema: "identity");

            migrationBuilder.DropTable(
                name: "organization_memberships",
                schema: "identity");

            migrationBuilder.DropTable(
                name: "user_accounts",
                schema: "identity");

            migrationBuilder.DropTable(
                name: "persons",
                schema: "identity");
        }
    }
}
