using Conduit.Articles.Infrastructure.Persistence.CommentNumbers;
using Microsoft.EntityFrameworkCore;

namespace Conduit.Articles.Infrastructure.Persistence;

public sealed class ArticlesSqliteDbContext(DbContextOptions<ArticlesSqliteDbContext> options)
    : ArticlesDbContext(options)
{
    public static void Configure(DbContextOptionsBuilder options, string connectionString) =>
        options.UseSqlite(connectionString);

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
        });
    }
}
