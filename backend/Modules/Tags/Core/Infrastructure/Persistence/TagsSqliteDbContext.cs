using Microsoft.EntityFrameworkCore;

namespace Conduit.Tags.Core.Infrastructure.Persistence;

public sealed class TagsSqliteDbContext(DbContextOptions<TagsSqliteDbContext> options)
    : TagsDbContext(options)
{
    // SQLite has no schemas, so the module name in the table name keeps the histories apart.
    public static void Configure(DbContextOptionsBuilder options, string connectionString) =>
        options.UseSqlite(
            connectionString,
            provider => provider.MigrationsHistoryTable($"__EFMigrationsHistory_{SchemaName}"));
}
