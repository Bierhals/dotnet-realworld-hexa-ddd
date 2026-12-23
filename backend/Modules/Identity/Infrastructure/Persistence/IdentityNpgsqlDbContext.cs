using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Migrations;

namespace Conduit.Identity.Infrastructure.Persistence;

public sealed class IdentityNpgsqlDbContext(DbContextOptions<IdentityNpgsqlDbContext> options)
    : IdentityDbContext(options)
{
    // Each module has its own migration history.
    public static void Configure(DbContextOptionsBuilder options, string connectionString) =>
        options.UseNpgsql(
            connectionString,
            provider => provider.MigrationsHistoryTable(HistoryRepository.DefaultTableName, SchemaName));
}
