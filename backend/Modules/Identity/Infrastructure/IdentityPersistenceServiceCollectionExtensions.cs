using System;
using Conduit.Identity.Application;
using Conduit.Identity.Domain;
using Conduit.Identity.Infrastructure.Persistence;
using Conduit.Shared.Application.DomainEvents;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.DependencyInjection;
using Wolverine.EntityFrameworkCore;

namespace Conduit.Identity.Infrastructure;

public static class IdentityPersistenceServiceCollectionExtensions
{
    public static IServiceCollection AddIdentityPersistence(
        this IServiceCollection services,
        Action<DbContextOptionsBuilder> configureDbContext)
    {
        // Registers the context and wires Wolverine's outbox into it, so that integration events
        // can be staged in the same transaction as the user change they announce.
        services.AddDbContextWithWolverineIntegration<IdentityDbContext>(configureDbContext);

        services.AddScoped<IUsersRepository, UsersRepository>();
        services.AddScoped<IUserFollowsRepository, UserFollowsRepository>();
        services.AddScoped<IUsersReadRepository, UsersReadRepository>();
        services.AddDomainEventSubscriptions();
        services.AddScoped<IUnitOfWork, IdentityUnitOfWork>();

        return services;
    }
}
