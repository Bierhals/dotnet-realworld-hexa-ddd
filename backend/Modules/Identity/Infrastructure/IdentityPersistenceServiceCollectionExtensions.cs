using System;
using Conduit.Identity.Application;
using Conduit.Identity.Domain;
using Conduit.Identity.Infrastructure.Persistence;
using Conduit.Shared.Infrastructure.Persistence;
using Microsoft.Extensions.DependencyInjection;
using Wolverine.EntityFrameworkCore;

namespace Conduit.Identity.Infrastructure;

public static class IdentityPersistenceServiceCollectionExtensions
{
    public static IServiceCollection AddIdentityPersistence(
        this IServiceCollection services,
        DatabaseProvider provider,
        string connectionString)
    {
        // Registers the context and wires Wolverine's outbox into it, so that integration events
        // can be staged in the same transaction as the user change they announce.
        //
        // Always inject the abstract type: the provider-specific type would be a second instance.
        // Forwarding with a lambda would avoid that, but Wolverine's code generation rejects it.
        switch (provider)
        {
            case DatabaseProvider.Sqlite:
                services.AddDbContextWithWolverineIntegration<IdentitySqliteDbContext>(
                    options => IdentitySqliteDbContext.Configure(options, connectionString));
                services.AddScoped<IdentityDbContext, IdentitySqliteDbContext>();
                break;
            case DatabaseProvider.Npgsql:
                services.AddDbContextWithWolverineIntegration<IdentityNpgsqlDbContext>(
                    options => IdentityNpgsqlDbContext.Configure(options, connectionString));
                services.AddScoped<IdentityDbContext, IdentityNpgsqlDbContext>();
                break;
            default:
                throw new ArgumentOutOfRangeException(nameof(provider), provider, "Unknown database provider.");
        }

        services.AddScoped<IUsersRepository, UsersRepository>();
        services.AddScoped<IUserFollowsRepository, UserFollowsRepository>();
        services.AddScoped<IUsersReadRepository, UsersReadRepository>();
        services.AddScoped<IUnitOfWork, IdentityUnitOfWork>();

        return services;
    }
}
