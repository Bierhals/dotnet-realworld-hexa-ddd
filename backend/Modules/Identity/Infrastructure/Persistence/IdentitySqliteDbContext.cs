using Microsoft.EntityFrameworkCore;

namespace Conduit.Identity.Infrastructure.Persistence;

public sealed class IdentitySqliteDbContext(DbContextOptions<IdentitySqliteDbContext> options)
    : IdentityDbContext(options)
{
    // Each module has its own migration history. SQLite has no schemas, so the table name differs.
    public static void Configure(DbContextOptionsBuilder options, string connectionString) =>
        options.UseSqlite(
            connectionString,
            provider => provider.MigrationsHistoryTable($"__EFMigrationsHistory_{SchemaName}"));
}
