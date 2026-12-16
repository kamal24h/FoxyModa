using System;
using Microsoft.EntityFrameworkCore.Migrations;
using Npgsql.EntityFrameworkCore.PostgreSQL.Metadata;

#nullable disable

namespace FoxyModa.Identity.Infrastructure.Migrations
{
    /// <inheritdoc />
    public partial class StoreSessions : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.CreateTable(
                name: "store_sessions",
                schema: "identity",
                columns: table => new
                {
                    id = table.Column<long>(type: "bigint", nullable: false)
                        .Annotation("Npgsql:ValueGenerationStrategy", NpgsqlValueGenerationStrategy.IdentityByDefaultColumn),
                    account_public_id = table.Column<Guid>(type: "uuid", nullable: false),
                    account_version = table.Column<long>(type: "bigint", nullable: false),
                    expires_at = table.Column<DateTimeOffset>(type: "timestamp with time zone", nullable: false),
                    public_id = table.Column<Guid>(type: "uuid", nullable: false),
                    created_at = table.Column<DateTimeOffset>(type: "timestamptz", nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_store_sessions", x => x.id);
                });

            migrationBuilder.CreateIndex(
                name: "IX_store_sessions_expires_at",
                schema: "identity",
                table: "store_sessions",
                column: "expires_at");

            migrationBuilder.CreateIndex(
                name: "IX_store_sessions_public_id",
                schema: "identity",
                table: "store_sessions",
                column: "public_id",
                unique: true);
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropTable(
                name: "store_sessions",
                schema: "identity");
        }
    }
}
