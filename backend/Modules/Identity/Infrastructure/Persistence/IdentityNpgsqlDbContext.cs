using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Migrations;

namespace Conduit.Identity.Infrastructure.Persistence;

public sealed class IdentityNpgsqlDbContext(DbContextOptions<IdentityNpgsqlDbContext> options)
    : IdentityDbContext(options)
{
    // Every module keeps its own migration history, in its own schema.
    public static void Configure(DbContextOptionsBuilder options, string connectionString) =>
        options.UseNpgsql(
            connectionString,
            provider => provider.MigrationsHistoryTable(HistoryRepository.DefaultTableName, SchemaName));
}
