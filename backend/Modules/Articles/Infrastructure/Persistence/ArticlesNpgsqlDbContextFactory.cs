using System;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Design;

namespace Conduit.Articles.Infrastructure.Persistence;

/// <summary>
/// Used by <c>dotnet ef</c> only. Aspire sets the connection string when it applies the migrations;
/// adding one needs no database.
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
