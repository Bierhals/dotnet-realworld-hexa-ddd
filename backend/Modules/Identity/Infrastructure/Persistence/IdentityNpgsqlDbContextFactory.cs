using System;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Design;

namespace Conduit.Identity.Infrastructure.Persistence;

/// <summary>
/// Used by <c>dotnet ef</c> only. Aspire sets the connection string when it applies the migrations;
/// adding one needs no database.
/// </summary>
internal sealed class IdentityNpgsqlDbContextFactory : IDesignTimeDbContextFactory<IdentityNpgsqlDbContext>
{
    public IdentityNpgsqlDbContext CreateDbContext(string[] args)
    {
        var options = new DbContextOptionsBuilder<IdentityNpgsqlDbContext>();
        IdentityNpgsqlDbContext.Configure(
            options,
            Environment.GetEnvironmentVariable("ConnectionStrings__conduit-db") ?? "Host=design-time");

        return new IdentityNpgsqlDbContext(options.Options);
    }
}
