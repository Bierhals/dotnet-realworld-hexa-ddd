using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Design;

namespace Conduit.Articles.Infrastructure.Persistence;

/// <summary>
/// Used by <c>dotnet ef</c> only, so that creating a migration needs neither the host nor a database.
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
