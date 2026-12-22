using Conduit.Articles.Domain;
using Microsoft.EntityFrameworkCore;

namespace Conduit.Articles.Infrastructure.Persistence;

/// <summary>
/// The model both database providers share. What only one of them needs belongs in
/// <see cref="ArticlesSqliteDbContext"/> or <see cref="ArticlesNpgsqlDbContext"/>. Everything else in the module
/// depends on this type only.
/// </summary>
public abstract class ArticlesDbContext(DbContextOptions options)
    : DbContext(options)
{
    public const string SchemaName = "Articles";

    /// <summary>
    /// The database object that hands out comment numbers. Providers that support sequences get a
    /// real sequence; the rest fall back to a counter table of the same name.
    /// </summary>
    public const string CommentNumbersName = "CommentNumbers";

    public DbSet<Article> Articles => Set<Article>();

    public DbSet<Comment> Comments => Set<Comment>();

    // Exposed for the read side only. Writes always go through the Article aggregate, which owns
    // these rows and keeps them consistent.
    public DbSet<ArticleFavorite> ArticleFavorites => Set<ArticleFavorite>();

    protected override void OnModelCreating(ModelBuilder modelBuilder)
    {
        modelBuilder.HasDefaultSchema(SchemaName);
        modelBuilder.ApplyConfigurationsFromAssembly(typeof(ArticlesDbContext).Assembly);
    }
}
