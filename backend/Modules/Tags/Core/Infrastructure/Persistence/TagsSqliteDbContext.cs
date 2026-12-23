using Microsoft.EntityFrameworkCore;

namespace Conduit.Tags.Core.Infrastructure.Persistence;

public sealed class TagsSqliteDbContext(DbContextOptions<TagsSqliteDbContext> options)
    : TagsDbContext(options)
{
    // Each module has its own migration history. SQLite has no schemas, so the table name differs.
    public static void Configure(DbContextOptionsBuilder options, string connectionString) =>
        options.UseSqlite(
            connectionString,
            provider => provider.MigrationsHistoryTable($"__EFMigrationsHistory_{SchemaName}"));
}
