using Microsoft.EntityFrameworkCore;

namespace Conduit.Identity.Infrastructure.Persistence;

public sealed class IdentitySqliteDbContext(DbContextOptions<IdentitySqliteDbContext> options)
    : IdentityDbContext(options)
{
    public static void Configure(DbContextOptionsBuilder options, string connectionString) =>
        options.UseSqlite(connectionString);
}
