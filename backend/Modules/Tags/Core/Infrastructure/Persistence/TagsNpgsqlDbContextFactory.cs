using System;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Design;

namespace Conduit.Tags.Core.Infrastructure.Persistence;

/// <summary>
/// Used by <c>dotnet ef</c> only. Aspire sets the connection string when it applies the migrations;
/// adding one needs no database.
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
