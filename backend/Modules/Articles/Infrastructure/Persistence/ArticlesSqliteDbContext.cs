using Conduit.Articles.Infrastructure.Persistence.CommentNumbers;
using Microsoft.EntityFrameworkCore;

namespace Conduit.Articles.Infrastructure.Persistence;

public sealed class ArticlesSqliteDbContext(DbContextOptions<ArticlesSqliteDbContext> options)
    : ArticlesDbContext(options)
{
    // SQLite has no schemas, so the module name in the table name keeps the histories apart.
    public static void Configure(DbContextOptionsBuilder options, string connectionString) =>
        options.UseSqlite(
            connectionString,
            provider => provider.MigrationsHistoryTable($"__EFMigrationsHistory_{SchemaName}"));

    protected override void OnModelCreating(ModelBuilder modelBuilder)
    {
        base.OnModelCreating(modelBuilder);

        // SQLite has no sequences, so a counter table of the same name stands in for one.
        modelBuilder.Entity<CommentNumberCounter>(builder =>
        {
            builder.ToTable(CommentNumbersName, SchemaName);
            builder.HasKey(counter => counter.Id);
            builder.Property(counter => counter.Id).ValueGeneratedNever();
            builder.Property(counter => counter.NextValue).IsRequired();

            // Starts at zero because the generator increments before it reads, so the first comment
            // gets number one.
            builder.HasData(new CommentNumberCounter
            {
                Id = CommentNumberCounter.SingletonId,
                NextValue = 0,
            });
        });
    }
}
