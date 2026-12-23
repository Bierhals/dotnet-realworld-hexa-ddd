using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Design;

namespace Conduit.Tags.Core.Infrastructure.Persistence;

/// <summary>
/// Used by <c>dotnet ef</c> only. Adding a migration needs no database.
/// </summary>
internal sealed class TagsSqliteDbContextFactory : IDesignTimeDbContextFactory<TagsSqliteDbContext>
{
    public TagsSqliteDbContext CreateDbContext(string[] args)
    {
        var options = new DbContextOptionsBuilder<TagsSqliteDbContext>();
        TagsSqliteDbContext.Configure(
            options,
            "Filename=design-time.db");

        return new TagsSqliteDbContext(options.Options);
    }
}
