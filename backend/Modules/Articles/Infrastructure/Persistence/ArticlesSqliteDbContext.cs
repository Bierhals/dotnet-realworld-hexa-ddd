using Conduit.Articles.Infrastructure.Persistence.CommentNumbers;
using Microsoft.EntityFrameworkCore;

namespace Conduit.Articles.Infrastructure.Persistence;

public sealed class ArticlesSqliteDbContext(DbContextOptions<ArticlesSqliteDbContext> options)
    : ArticlesDbContext(options)
{
    // Each module has its own migration history. SQLite has no schemas, so the table name differs.
    public static void Configure(DbContextOptionsBuilder options, string connectionString) =>
        options.UseSqlite(
            connectionString,
            provider => provider.MigrationsHistoryTable($"__EFMigrationsHistory_{SchemaName}"));

    protected override void OnModelCreating(ModelBuilder modelBuilder)
    {
        base.OnModelCreating(modelBuilder);

        // SQLite has no sequences, so a counter table replaces it.
        modelBuilder.Entity<CommentNumberCounter>(builder =>
        {
            builder.ToTable(CommentNumbersName, SchemaName);
            builder.HasKey(counter => counter.Id);
            builder.Property(counter => counter.Id).ValueGeneratedNever();
            builder.Property(counter => counter.NextValue).IsRequired();

            // The generator increments before it reads, so the first comment gets number 1.
            builder.HasData(new CommentNumberCounter
            {
                Id = CommentNumberCounter.SingletonId,
                NextValue = 0,
            });
        });
    }
}
