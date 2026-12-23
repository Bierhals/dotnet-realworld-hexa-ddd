using Conduit.Identity.Domain;
using Microsoft.EntityFrameworkCore;

namespace Conduit.Identity.Infrastructure.Persistence;

/// <summary>
/// The model shared by all databases. Specifics belong in <see cref="IdentitySqliteDbContext"/> or
/// <see cref="IdentityNpgsqlDbContext"/>.
/// </summary>
public abstract class IdentityDbContext(DbContextOptions options)
    : DbContext(options)
{
    public const string SchemaName = "Identity";

    public DbSet<User> Users => Set<User>();
    public DbSet<UserFollow> UserFollows => Set<UserFollow>();

    protected override void OnModelCreating(ModelBuilder modelBuilder)
    {
        modelBuilder.HasDefaultSchema(SchemaName);
        modelBuilder.ApplyConfigurationsFromAssembly(typeof(IdentityDbContext).Assembly);
    }
}
