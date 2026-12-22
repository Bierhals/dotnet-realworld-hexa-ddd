using System;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Design;

namespace Conduit.Articles.Infrastructure.Persistence;

/// <summary>
/// Used by <c>dotnet ef</c> only. Creating a migration needs no database; when Aspire applies the
/// migrations, it passes the connection string in the environment.
/// </summary>
internal sealed class ArticlesNpgsqlDbContextFactory : IDesignTimeDbContextFactory<ArticlesNpgsqlDbContext>
{
    public ArticlesNpgsqlDbContext CreateDbContext(string[] args)
    {
        var options = new DbContextOptionsBuilder<ArticlesNpgsqlDbContext>();
        ArticlesNpgsqlDbContext.Configure(
            options,
            Environment.GetEnvironmentVariable("ConnectionStrings__conduit-db") ?? "Host=design-time");

        return new ArticlesNpgsqlDbContext(options.Options);
    }
}
