using System;
using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace Conduit.Identity.Infrastructure.Persistence.Migrations.Npgsql;

/// <inheritdoc />
public partial class _20261222113201_InitialCreate : Migration
{
    /// <inheritdoc />
    protected override void Up(MigrationBuilder migrationBuilder)
    {
        migrationBuilder.EnsureSchema(
            name: "Identity");

        migrationBuilder.CreateTable(
            name: "UserFollows",
            schema: "Identity",
            columns: table => new
            {
                Id = table.Column<Guid>(type: "uuid", nullable: false),
                FollowedUserId = table.Column<Guid>(type: "uuid", nullable: false),
                FollowerUserId = table.Column<Guid>(type: "uuid", nullable: false)
            },
            constraints: table =>
            {
                table.PrimaryKey("PK_UserFollows", x => x.Id);
            });

        migrationBuilder.CreateTable(
            name: "Users",
            schema: "Identity",
            columns: table => new
            {
                Id = table.Column<Guid>(type: "uuid", nullable: false),
                Username = table.Column<string>(type: "character varying(255)", maxLength: 255, nullable: false),
                Email = table.Column<string>(type: "character varying(254)", maxLength: 254, nullable: false),
                Bio = table.Column<string>(type: "text", nullable: true),
                Image = table.Column<string>(type: "character varying(2048)", maxLength: 2048, nullable: true),
                PasswordHash = table.Column<string>(type: "text", nullable: false)
            },
            constraints: table =>
            {
                table.PrimaryKey("PK_Users", x => x.Id);
            });

        migrationBuilder.CreateIndex(
            name: "IX_UserFollows_FollowedUserId_FollowerUserId",
            schema: "Identity",
            table: "UserFollows",
            columns: new[] { "FollowedUserId", "FollowerUserId" },
            unique: true);

        migrationBuilder.CreateIndex(
            name: "IX_Users_Email",
            schema: "Identity",
            table: "Users",
            column: "Email",
            unique: true);

        migrationBuilder.CreateIndex(
            name: "IX_Users_Username",
            schema: "Identity",
            table: "Users",
            column: "Username",
            unique: true);
    }

    /// <inheritdoc />
    protected override void Down(MigrationBuilder migrationBuilder)
    {
        migrationBuilder.DropTable(
            name: "UserFollows",
            schema: "Identity");

        migrationBuilder.DropTable(
            name: "Users",
            schema: "Identity");
    }
}
