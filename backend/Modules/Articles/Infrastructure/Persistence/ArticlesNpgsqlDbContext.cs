using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Migrations;

namespace Conduit.Articles.Infrastructure.Persistence;

public sealed class ArticlesNpgsqlDbContext(DbContextOptions<ArticlesNpgsqlDbContext> options)
    : ArticlesDbContext(options)
{
    // Each module has its own migration history.
    public static void Configure(DbContextOptionsBuilder options, string connectionString) =>
        options.UseNpgsql(
            connectionString,
            provider => provider.MigrationsHistoryTable(HistoryRepository.DefaultTableName, SchemaName));

    protected override void OnModelCreating(ModelBuilder modelBuilder)
    {
        base.OnModelCreating(modelBuilder);

        modelBuilder.HasSequence<int>(CommentNumbersName, SchemaName).StartsAt(1).IncrementsBy(1);
    }
}
