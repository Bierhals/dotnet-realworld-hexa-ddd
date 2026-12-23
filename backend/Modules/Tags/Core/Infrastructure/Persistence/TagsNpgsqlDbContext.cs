using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Migrations;

namespace Conduit.Tags.Core.Infrastructure.Persistence;

public sealed class TagsNpgsqlDbContext(DbContextOptions<TagsNpgsqlDbContext> options)
    : TagsDbContext(options)
{
    // Every module keeps its own migration history, in its own schema.
    public static void Configure(DbContextOptionsBuilder options, string connectionString) =>
        options.UseNpgsql(
            connectionString,
            provider => provider.MigrationsHistoryTable(HistoryRepository.DefaultTableName, SchemaName));
}
