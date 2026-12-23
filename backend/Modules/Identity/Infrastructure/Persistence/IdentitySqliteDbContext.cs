using Microsoft.EntityFrameworkCore;

namespace Conduit.Identity.Infrastructure.Persistence;

public sealed class IdentitySqliteDbContext(DbContextOptions<IdentitySqliteDbContext> options)
    : IdentityDbContext(options)
{
    // SQLite has no schemas, so the module name in the table name keeps the histories apart.
    public static void Configure(DbContextOptionsBuilder options, string connectionString) =>
        options.UseSqlite(
            connectionString,
            provider => provider.MigrationsHistoryTable($"__EFMigrationsHistory_{SchemaName}"));
}
