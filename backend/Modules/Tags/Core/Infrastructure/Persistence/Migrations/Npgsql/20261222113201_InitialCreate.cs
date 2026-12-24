using System;
using System.Collections.Generic;
using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace Conduit.Tags.Core.Infrastructure.Persistence.Migrations.Npgsql;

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
                Id = table.Column<Guid>(type: "uuid", nullable: false),
                Revision = table.Column<int>(type: "integer", nullable: false),
                IsDeleted = table.Column<bool>(type: "boolean", nullable: false),
                TagNames = table.Column<List<string>>(type: "text[]", nullable: false)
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
                Id = table.Column<string>(type: "character varying(64)", maxLength: 64, nullable: false),
                ReferenceCount = table.Column<int>(type: "integer", nullable: false)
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
