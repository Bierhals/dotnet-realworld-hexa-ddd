using Conduit.Tags.Core.Domain;
using Microsoft.EntityFrameworkCore;

namespace Conduit.Tags.Core.Infrastructure.Persistence;

/// <summary>
/// The model both database providers share. What only one of them needs belongs in
/// <see cref="TagsSqliteDbContext"/> or <see cref="TagsNpgsqlDbContext"/>. Everything else in the module
/// depends on this type only.
/// </summary>
public abstract class TagsDbContext(DbContextOptions options) : DbContext(options)
{
    public const string SchemaName = "Tags";

    public DbSet<Tag> Tags => Set<Tag>();

    public DbSet<ArticleTagUsage> ArticleTagUsages => Set<ArticleTagUsage>();

    protected override void OnModelCreating(ModelBuilder modelBuilder)
    {
        modelBuilder.HasDefaultSchema(SchemaName);
        modelBuilder.ApplyConfigurationsFromAssembly(typeof(TagsDbContext).Assembly);
    }
}
