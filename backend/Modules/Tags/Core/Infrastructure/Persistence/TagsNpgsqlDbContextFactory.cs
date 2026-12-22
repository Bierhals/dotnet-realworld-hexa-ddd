using System;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Design;

namespace Conduit.Tags.Core.Infrastructure.Persistence;

/// <summary>
/// Used by <c>dotnet ef</c> only. Creating a migration needs no database; when Aspire applies the
/// migrations, it passes the connection string in the environment.
/// </summary>
internal sealed class TagsNpgsqlDbContextFactory : IDesignTimeDbContextFactory<TagsNpgsqlDbContext>
{
    public TagsNpgsqlDbContext CreateDbContext(string[] args)
    {
        var options = new DbContextOptionsBuilder<TagsNpgsqlDbContext>();
        TagsNpgsqlDbContext.Configure(
            options,
            Environment.GetEnvironmentVariable("ConnectionStrings__conduit-db") ?? "Host=design-time");

        return new TagsNpgsqlDbContext(options.Options);
    }
}
