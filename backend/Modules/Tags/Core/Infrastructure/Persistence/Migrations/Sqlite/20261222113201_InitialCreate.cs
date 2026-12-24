using System;
using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace Conduit.Tags.Core.Infrastructure.Persistence.Migrations.Sqlite;

/// <inheritdoc />
public partial class _20261222113201_InitialCreate : Migration
{
    /// <inheritdoc />
    protected override void Up(MigrationBuilder migrationBuilder)
    {
        migrationBuilder.EnsureSchema(
            name: "Tags");

        migrationBuilder.CreateTable(
            name: "ArticleTagUsages",
            schema: "Tags",
            columns: table => new
            {
                Id = table.Column<Guid>(type: "TEXT", nullable: false),
                Revision = table.Column<int>(type: "INTEGER", nullable: false),
                IsDeleted = table.Column<bool>(type: "INTEGER", nullable: false),
                TagNames = table.Column<string>(type: "TEXT", nullable: false)
            },
            constraints: table =>
            {
                table.PrimaryKey("PK_ArticleTagUsages", x => x.Id);
            });

        migrationBuilder.CreateTable(
            name: "Tags",
            schema: "Tags",
            columns: table => new
            {
                Id = table.Column<string>(type: "TEXT", maxLength: 64, nullable: false),
                ReferenceCount = table.Column<int>(type: "INTEGER", nullable: false)
            },
            constraints: table =>
            {
                table.PrimaryKey("PK_Tags", x => x.Id);
            });
    }

    /// <inheritdoc />
    protected override void Down(MigrationBuilder migrationBuilder)
    {
        migrationBuilder.DropTable(
            name: "ArticleTagUsages",
            schema: "Tags");

        migrationBuilder.DropTable(
            name: "Tags",
            schema: "Tags");
    }
}
