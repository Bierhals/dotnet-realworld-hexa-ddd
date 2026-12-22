using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Design;

namespace Conduit.Identity.Infrastructure.Persistence;

/// <summary>
/// Used by <c>dotnet ef</c> only, so that creating a migration needs neither the host nor a database.
/// </summary>
internal sealed class IdentitySqliteDbContextFactory : IDesignTimeDbContextFactory<IdentitySqliteDbContext>
{
    public IdentitySqliteDbContext CreateDbContext(string[] args)
    {
        var options = new DbContextOptionsBuilder<IdentitySqliteDbContext>();
        IdentitySqliteDbContext.Configure(
            options,
            "Filename=design-time.db");

        return new IdentitySqliteDbContext(options.Options);
    }
}
