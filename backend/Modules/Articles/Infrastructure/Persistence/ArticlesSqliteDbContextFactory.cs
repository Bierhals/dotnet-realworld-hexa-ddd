using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Design;

namespace Conduit.Articles.Infrastructure.Persistence;

/// <summary>
/// Used by <c>dotnet ef</c> only. Adding a migration needs no database.
/// </summary>
internal sealed class ArticlesSqliteDbContextFactory : IDesignTimeDbContextFactory<ArticlesSqliteDbContext>
{
    public ArticlesSqliteDbContext CreateDbContext(string[] args)
    {
        var options = new DbContextOptionsBuilder<ArticlesSqliteDbContext>();
        ArticlesSqliteDbContext.Configure(
            options,
            "Filename=design-time.db");

        return new ArticlesSqliteDbContext(options.Options);
    }
}
