using System;
using Microsoft.EntityFrameworkCore.Migrations;
using Npgsql.EntityFrameworkCore.PostgreSQL.Metadata;

#nullable disable

namespace FoxyModa.Identity.Infrastructure.Migrations
{
    /// <inheritdoc />
    public partial class MobileChallenges : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.CreateTable(
                name: "mobile_challenges",
                schema: "identity",
                columns: table => new
                {
                    id = table.Column<long>(type: "bigint", nullable: false)
                        .Annotation("Npgsql:ValueGenerationStrategy", NpgsqlValueGenerationStrategy.IdentityByDefaultColumn),
                    mobile_key = table.Column<string>(type: "character varying(64)", maxLength: 64, nullable: false),
                    nonce = table.Column<Guid>(type: "uuid", nullable: false),
                    account_public_id = table.Column<Guid>(type: "uuid", nullable: true),
                    step = table.Column<short>(type: "smallint", nullable: false),
                    digest = table.Column<byte[]>(type: "bytea", nullable: false),
                    window_start = table.Column<DateTimeOffset>(type: "timestamp with time zone", nullable: false),
                    next_send = table.Column<DateTimeOffset>(type: "timestamp with time zone", nullable: false),
                    deadline = table.Column<DateTimeOffset>(type: "timestamp with time zone", nullable: false),
                    sends = table.Column<int>(type: "integer", nullable: false),
                    attempts = table.Column<int>(type: "integer", nullable: false),
                    public_id = table.Column<Guid>(type: "uuid", nullable: false),
                    created_at = table.Column<DateTimeOffset>(type: "timestamptz", nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_mobile_challenges", x => x.id);
                });

            migrationBuilder.CreateIndex(
                name: "IX_mobile_challenges_mobile_key",
                schema: "identity",
                table: "mobile_challenges",
                column: "mobile_key",
                unique: true);

            migrationBuilder.CreateIndex(
                name: "IX_mobile_challenges_public_id",
                schema: "identity",
                table: "mobile_challenges",
                column: "public_id",
                unique: true);

            migrationBuilder.CreateIndex(
                name: "IX_mobile_challenges_window_start",
                schema: "identity",
                table: "mobile_challenges",
                column: "window_start");
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropTable(
                name: "mobile_challenges",
                schema: "identity");
        }
    }
}
