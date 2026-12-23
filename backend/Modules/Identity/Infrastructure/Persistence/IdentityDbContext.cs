using Conduit.Identity.Domain;
using Microsoft.EntityFrameworkCore;

namespace Conduit.Identity.Infrastructure.Persistence;

/// <summary>
/// The model both database providers share. What only one of them needs belongs in
/// <see cref="IdentitySqliteDbContext"/> or <see cref="IdentityNpgsqlDbContext"/>. Everything else in the module
/// depends on this type only.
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
