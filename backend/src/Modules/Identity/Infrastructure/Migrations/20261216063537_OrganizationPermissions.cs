using System;
using Microsoft.EntityFrameworkCore.Migrations;
using Npgsql.EntityFrameworkCore.PostgreSQL.Metadata;

#nullable disable

namespace FoxyModa.Identity.Infrastructure.Migrations
{
    /// <inheritdoc />
    public partial class OrganizationPermissions : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropForeignKey(
                name: "FK_role_assignments_organization_memberships_membership_id",
                schema: "identity",
                table: "role_assignments");

            migrationBuilder.AddColumn<long>(
                name: "organization_id",
                schema: "identity",
                table: "role_assignments",
                type: "bigint",
                nullable: false,
                defaultValue: 0L);

            migrationBuilder.AddUniqueConstraint(
                name: "AK_organization_memberships_id_organization_id",
                schema: "identity",
                table: "organization_memberships",
                columns: new[] { "id", "organization_id" });

            migrationBuilder.CreateTable(
                name: "permissions",
                schema: "identity",
                columns: table => new
                {
                    id = table.Column<long>(type: "bigint", nullable: false)
                        .Annotation("Npgsql:ValueGenerationStrategy", NpgsqlValueGenerationStrategy.IdentityByDefaultColumn),
                    code = table.Column<string>(type: "character varying(128)", maxLength: 128, nullable: false),
                    delegable = table.Column<bool>(type: "boolean", nullable: false),
                    public_id = table.Column<Guid>(type: "uuid", nullable: false),
                    created_at = table.Column<DateTimeOffset>(type: "timestamptz", nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_permissions", x => x.id);
                    table.UniqueConstraint("AK_permissions_code", x => x.code);
                    table.CheckConstraint("ck_permission", "btrim(code) <> ''");
                });

            migrationBuilder.CreateTable(
                name: "roles",
                schema: "identity",
                columns: table => new
                {
                    id = table.Column<long>(type: "bigint", nullable: false)
                        .Annotation("Npgsql:ValueGenerationStrategy", NpgsqlValueGenerationStrategy.IdentityByDefaultColumn),
                    organization_id = table.Column<long>(type: "bigint", nullable: false),
                    code = table.Column<string>(type: "character varying(64)", maxLength: 64, nullable: false),
                    public_id = table.Column<Guid>(type: "uuid", nullable: false),
                    created_at = table.Column<DateTimeOffset>(type: "timestamptz", nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_roles", x => x.id);
                    table.UniqueConstraint("AK_roles_organization_id_code", x => new { x.organization_id, x.code });
                    table.CheckConstraint("ck_role", "organization_id > 0 AND btrim(code) <> ''");
                });

            migrationBuilder.CreateTable(
                name: "permission_scopes",
                schema: "identity",
                columns: table => new
                {
                    id = table.Column<long>(type: "bigint", nullable: false)
                        .Annotation("Npgsql:ValueGenerationStrategy", NpgsqlValueGenerationStrategy.IdentityByDefaultColumn),
                    permission_code = table.Column<string>(type: "character varying(128)", maxLength: 128, nullable: false),
                    scope = table.Column<short>(type: "smallint", nullable: false),
                    public_id = table.Column<Guid>(type: "uuid", nullable: false),
                    created_at = table.Column<DateTimeOffset>(type: "timestamptz", nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_permission_scopes", x => x.id);
                    table.UniqueConstraint("AK_permission_scopes_permission_code_scope", x => new { x.permission_code, x.scope });
                    table.CheckConstraint("ck_scope", "scope IN (1,2,3)");
                    table.ForeignKey(
                        name: "FK_permission_scopes_permissions_permission_code",
                        column: x => x.permission_code,
                        principalSchema: "identity",
                        principalTable: "permissions",
                        principalColumn: "code",
                        onDelete: ReferentialAction.Restrict);
                });

            migrationBuilder.CreateTable(
                name: "permission_overrides",
                schema: "identity",
                columns: table => new
                {
                    id = table.Column<long>(type: "bigint", nullable: false)
                        .Annotation("Npgsql:ValueGenerationStrategy", NpgsqlValueGenerationStrategy.IdentityByDefaultColumn),
                    membership_id = table.Column<long>(type: "bigint", nullable: false),
                    permission_code = table.Column<string>(type: "character varying(128)", maxLength: 128, nullable: false),
                    scope = table.Column<short>(type: "smallint", nullable: false),
                    effect = table.Column<short>(type: "smallint", nullable: false),
                    valid_from = table.Column<DateTimeOffset>(type: "timestamp with time zone", nullable: false),
                    valid_until = table.Column<DateTimeOffset>(type: "timestamp with time zone", nullable: false),
                    reason = table.Column<string>(type: "character varying(500)", maxLength: 500, nullable: false),
                    granted_by = table.Column<Guid>(type: "uuid", nullable: false),
                    approved_by = table.Column<Guid>(type: "uuid", nullable: false),
                    public_id = table.Column<Guid>(type: "uuid", nullable: false),
                    created_at = table.Column<DateTimeOffset>(type: "timestamptz", nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_permission_overrides", x => x.id);
                    table.CheckConstraint("ck_override", "effect IN (1,2) AND valid_from < valid_until AND btrim(reason) <> '' AND granted_by <> '00000000-0000-0000-0000-000000000000' AND approved_by <> '00000000-0000-0000-0000-000000000000'");
                    table.ForeignKey(
                        name: "FK_permission_overrides_organization_memberships_membership_id",
                        column: x => x.membership_id,
                        principalSchema: "identity",
                        principalTable: "organization_memberships",
                        principalColumn: "id",
                        onDelete: ReferentialAction.Restrict);
                    table.ForeignKey(
                        name: "FK_permission_overrides_permission_scopes_permission_code_scope",
                        columns: x => new { x.permission_code, x.scope },
                        principalSchema: "identity",
                        principalTable: "permission_scopes",
                        principalColumns: new[] { "permission_code", "scope" },
                        onDelete: ReferentialAction.Restrict);
                });

            migrationBuilder.CreateTable(
                name: "role_permissions",
                schema: "identity",
                columns: table => new
                {
                    id = table.Column<long>(type: "bigint", nullable: false)
                        .Annotation("Npgsql:ValueGenerationStrategy", NpgsqlValueGenerationStrategy.IdentityByDefaultColumn),
                    organization_id = table.Column<long>(type: "bigint", nullable: false),
                    role_code = table.Column<string>(type: "character varying(64)", maxLength: 64, nullable: false),
                    permission_code = table.Column<string>(type: "character varying(128)", maxLength: 128, nullable: false),
                    scope = table.Column<short>(type: "smallint", nullable: false),
                    public_id = table.Column<Guid>(type: "uuid", nullable: false),
                    created_at = table.Column<DateTimeOffset>(type: "timestamptz", nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_role_permissions", x => x.id);
                    table.ForeignKey(
                        name: "FK_role_permissions_permission_scopes_permission_code_scope",
                        columns: x => new { x.permission_code, x.scope },
                        principalSchema: "identity",
                        principalTable: "permission_scopes",
                        principalColumns: new[] { "permission_code", "scope" },
                        onDelete: ReferentialAction.Restrict);
                    table.ForeignKey(
                        name: "FK_role_permissions_roles_organization_id_role_code",
                        columns: x => new { x.organization_id, x.role_code },
                        principalSchema: "identity",
                        principalTable: "roles",
                        principalColumns: new[] { "organization_id", "code" },
                        onDelete: ReferentialAction.Restrict);
                });

            // Preserve assignments without inventing any permissions. PostgreSQL 17 has no uuidv7().
            migrationBuilder.Sql("""
                UPDATE identity.role_assignments a SET organization_id = m.organization_id
                FROM identity.organization_memberships m WHERE m.id = a.membership_id;
                ALTER TABLE identity.role_assignments ALTER COLUMN organization_id DROP DEFAULT;
                INSERT INTO identity.roles (organization_id, code, public_id, created_at)
                SELECT organization_id, code,
                    (lpad(to_hex(floor(extract(epoch FROM clock_timestamp()) * 1000)::bigint), 12, '0')
                     || '7' || right(replace(gen_random_uuid()::text, '-', ''), 19))::uuid, now()
                FROM (SELECT DISTINCT organization_id, code FROM identity.role_assignments) legacy;
                """);

            migrationBuilder.CreateIndex(
                name: "IX_role_assignments_membership_id_organization_id",
                schema: "identity",
                table: "role_assignments",
                columns: new[] { "membership_id", "organization_id" });

            migrationBuilder.CreateIndex(
                name: "IX_role_assignments_organization_id_code",
                schema: "identity",
                table: "role_assignments",
                columns: new[] { "organization_id", "code" });

            migrationBuilder.CreateIndex(
                name: "IX_permission_overrides_membership_id_permission_code_valid_un~",
                schema: "identity",
                table: "permission_overrides",
                columns: new[] { "membership_id", "permission_code", "valid_until" });

            migrationBuilder.CreateIndex(
                name: "IX_permission_overrides_permission_code_scope",
                schema: "identity",
                table: "permission_overrides",
                columns: new[] { "permission_code", "scope" });

            migrationBuilder.CreateIndex(
                name: "IX_permission_overrides_public_id",
                schema: "identity",
                table: "permission_overrides",
                column: "public_id",
                unique: true);

            migrationBuilder.CreateIndex(
                name: "IX_permission_scopes_public_id",
                schema: "identity",
                table: "permission_scopes",
                column: "public_id",
                unique: true);

            migrationBuilder.CreateIndex(
                name: "IX_permissions_public_id",
                schema: "identity",
                table: "permissions",
                column: "public_id",
                unique: true);

            migrationBuilder.CreateIndex(
                name: "IX_role_permissions_organization_id_role_code_permission_code_~",
                schema: "identity",
                table: "role_permissions",
                columns: new[] { "organization_id", "role_code", "permission_code", "scope" },
                unique: true);

            migrationBuilder.CreateIndex(
                name: "IX_role_permissions_permission_code_scope",
                schema: "identity",
                table: "role_permissions",
                columns: new[] { "permission_code", "scope" });

            migrationBuilder.CreateIndex(
                name: "IX_role_permissions_public_id",
                schema: "identity",
                table: "role_permissions",
                column: "public_id",
                unique: true);

            migrationBuilder.CreateIndex(
                name: "IX_roles_public_id",
                schema: "identity",
                table: "roles",
                column: "public_id",
                unique: true);

            migrationBuilder.AddForeignKey(
                name: "FK_role_assignments_organization_memberships_membership_id_org~",
                schema: "identity",
                table: "role_assignments",
                columns: new[] { "membership_id", "organization_id" },
                principalSchema: "identity",
                principalTable: "organization_memberships",
                principalColumns: new[] { "id", "organization_id" },
                onDelete: ReferentialAction.Cascade);

            migrationBuilder.AddForeignKey(
                name: "FK_role_assignments_roles_organization_id_code",
                schema: "identity",
                table: "role_assignments",
                columns: new[] { "organization_id", "code" },
                principalSchema: "identity",
                principalTable: "roles",
                principalColumns: new[] { "organization_id", "code" },
                onDelete: ReferentialAction.Restrict);
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropForeignKey(
                name: "FK_role_assignments_organization_memberships_membership_id_org~",
                schema: "identity",
                table: "role_assignments");

            migrationBuilder.DropForeignKey(
                name: "FK_role_assignments_roles_organization_id_code",
                schema: "identity",
                table: "role_assignments");

            migrationBuilder.DropTable(
                name: "permission_overrides",
                schema: "identity");

            migrationBuilder.DropTable(
                name: "role_permissions",
                schema: "identity");

            migrationBuilder.DropTable(
                name: "permission_scopes",
                schema: "identity");

            migrationBuilder.DropTable(
                name: "roles",
                schema: "identity");

            migrationBuilder.DropTable(
                name: "permissions",
                schema: "identity");

            migrationBuilder.DropIndex(
                name: "IX_role_assignments_membership_id_organization_id",
                schema: "identity",
                table: "role_assignments");

            migrationBuilder.DropIndex(
                name: "IX_role_assignments_organization_id_code",
                schema: "identity",
                table: "role_assignments");

            migrationBuilder.DropUniqueConstraint(
                name: "AK_organization_memberships_id_organization_id",
                schema: "identity",
                table: "organization_memberships");

            migrationBuilder.DropColumn(
                name: "organization_id",
                schema: "identity",
                table: "role_assignments");

            migrationBuilder.AddForeignKey(
                name: "FK_role_assignments_organization_memberships_membership_id",
                schema: "identity",
                table: "role_assignments",
                column: "membership_id",
                principalSchema: "identity",
                principalTable: "organization_memberships",
                principalColumn: "id",
                onDelete: ReferentialAction.Cascade);
        }
    }
}
