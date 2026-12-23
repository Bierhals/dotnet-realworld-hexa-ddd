using Conduit.Tags.Core.Domain;
using Microsoft.EntityFrameworkCore;

namespace Conduit.Tags.Core.Infrastructure.Persistence;

/// <summary>
/// The model shared by all databases. Specifics belong in <see cref="TagsSqliteDbContext"/> or
/// <see cref="TagsNpgsqlDbContext"/>.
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
