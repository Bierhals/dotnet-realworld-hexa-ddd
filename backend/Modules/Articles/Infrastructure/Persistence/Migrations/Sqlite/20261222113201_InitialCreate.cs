using System;
using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace Conduit.Articles.Infrastructure.Persistence.Migrations.Sqlite;

/// <inheritdoc />
public partial class _20261222113201_InitialCreate : Migration
{
    /// <inheritdoc />
    protected override void Up(MigrationBuilder migrationBuilder)
    {
        migrationBuilder.EnsureSchema(
            name: "Articles");

        migrationBuilder.CreateTable(
            name: "ArticleFavorites",
            schema: "Articles",
            columns: table => new
            {
                Id = table.Column<Guid>(type: "TEXT", nullable: false),
                ArticleId = table.Column<Guid>(type: "TEXT", nullable: false),
                UserId = table.Column<Guid>(type: "TEXT", nullable: false)
            },
            constraints: table =>
            {
                table.PrimaryKey("PK_ArticleFavorites", x => x.Id);
            });

        migrationBuilder.CreateTable(
            name: "Articles",
            schema: "Articles",
            columns: table => new
            {
                Id = table.Column<Guid>(type: "TEXT", nullable: false),
                Slug = table.Column<string>(type: "TEXT", maxLength: 45, nullable: false),
                Title = table.Column<string>(type: "TEXT", maxLength: 255, nullable: false),
                Description = table.Column<string>(type: "TEXT", maxLength: 1024, nullable: false),
                Body = table.Column<string>(type: "TEXT", nullable: false),
                AuthorId = table.Column<Guid>(type: "TEXT", nullable: false),
                CreatedAtUtc = table.Column<DateTime>(type: "TEXT", nullable: false),
                UpdatedAtUtc = table.Column<DateTime>(type: "TEXT", nullable: false),
                Revision = table.Column<int>(type: "INTEGER", nullable: false)
            },
            constraints: table =>
            {
                table.PrimaryKey("PK_Articles", x => x.Id);
            });

        migrationBuilder.CreateTable(
            name: "CommentNumbers",
            schema: "Articles",
            columns: table => new
            {
                Id = table.Column<int>(type: "INTEGER", nullable: false),
                NextValue = table.Column<int>(type: "INTEGER", nullable: false)
            },
            constraints: table =>
            {
                table.PrimaryKey("PK_CommentNumbers", x => x.Id);
            });

        migrationBuilder.CreateTable(
            name: "Comments",
            schema: "Articles",
            columns: table => new
            {
                Id = table.Column<int>(type: "INTEGER", nullable: false),
                ArticleId = table.Column<Guid>(type: "TEXT", nullable: false),
                AuthorId = table.Column<Guid>(type: "TEXT", nullable: false),
                Body = table.Column<string>(type: "TEXT", nullable: false),
                CreatedAtUtc = table.Column<DateTime>(type: "TEXT", nullable: false),
                UpdatedAtUtc = table.Column<DateTime>(type: "TEXT", nullable: false)
            },
            constraints: table =>
            {
                table.PrimaryKey("PK_Comments", x => x.Id);
            });

        migrationBuilder.CreateTable(
            name: "ArticleTags",
            schema: "Articles",
            columns: table => new
            {
                TagName = table.Column<string>(type: "TEXT", maxLength: 64, nullable: false),
                ArticleId = table.Column<Guid>(type: "TEXT", nullable: false)
            },
            constraints: table =>
            {
                table.PrimaryKey("PK_ArticleTags", x => new { x.ArticleId, x.TagName });
                table.ForeignKey(
                    name: "FK_ArticleTags_Articles_ArticleId",
                    column: x => x.ArticleId,
                    principalSchema: "Articles",
                    principalTable: "Articles",
                    principalColumn: "Id",
                    onDelete: ReferentialAction.Cascade);
            });

        migrationBuilder.InsertData(
            schema: "Articles",
            table: "CommentNumbers",
            columns: new[] { "Id", "NextValue" },
            values: new object[] { 1, 0 });

        migrationBuilder.CreateIndex(
            name: "IX_ArticleFavorites_ArticleId_UserId",
            schema: "Articles",
            table: "ArticleFavorites",
            columns: new[] { "ArticleId", "UserId" },
            unique: true);

        migrationBuilder.CreateIndex(
            name: "IX_Articles_AuthorId",
            schema: "Articles",
            table: "Articles",
            column: "AuthorId");

        migrationBuilder.CreateIndex(
            name: "IX_Articles_Slug",
            schema: "Articles",
            table: "Articles",
            column: "Slug");

        migrationBuilder.CreateIndex(
            name: "IX_Comments_ArticleId",
            schema: "Articles",
            table: "Comments",
            column: "ArticleId");
    }

    /// <inheritdoc />
    protected override void Down(MigrationBuilder migrationBuilder)
    {
        migrationBuilder.DropTable(
            name: "ArticleFavorites",
            schema: "Articles");

        migrationBuilder.DropTable(
            name: "ArticleTags",
            schema: "Articles");

        migrationBuilder.DropTable(
            name: "CommentNumbers",
            schema: "Articles");

        migrationBuilder.DropTable(
            name: "Comments",
            schema: "Articles");

        migrationBuilder.DropTable(
            name: "Articles",
            schema: "Articles");
    }
}
