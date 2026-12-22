using Microsoft.EntityFrameworkCore;

namespace Conduit.Articles.Infrastructure.Persistence;

public sealed class ArticlesNpgsqlDbContext(DbContextOptions<ArticlesNpgsqlDbContext> options)
    : ArticlesDbContext(options)
{
    public static void Configure(DbContextOptionsBuilder options, string connectionString) =>
        options.UseNpgsql(connectionString);

    protected override void OnModelCreating(ModelBuilder modelBuilder)
    {
        base.OnModelCreating(modelBuilder);

        modelBuilder.HasSequence<int>(CommentNumbersName, SchemaName).StartsAt(1).IncrementsBy(1);
    }
}
