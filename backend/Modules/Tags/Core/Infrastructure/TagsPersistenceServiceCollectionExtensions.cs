using System;
using Conduit.Shared.Infrastructure.Persistence;
using Conduit.Tags.Core.Application;
using Conduit.Tags.Core.Domain;
using Conduit.Tags.Core.Infrastructure.Persistence;
using Microsoft.Extensions.DependencyInjection;
using Wolverine.EntityFrameworkCore;

namespace Conduit.Tags.Core.Infrastructure;

public static class TagsPersistenceServiceCollectionExtensions
{
    public static IServiceCollection AddTagsPersistence(
        this IServiceCollection services,
        DatabaseProvider provider,
        string connectionString)
    {
        // Registers the context and wires Wolverine's outbox into it, so that integration events
        // can be staged in the same transaction as the tag change they announce.
        //
        // The second registration in each case has to name the type instead of forwarding with a
        // lambda, which Wolverine's code generation rejects. It creates its own instance, so nothing
        // may ask for the provider-specific type directly.
        switch (provider)
        {
            case DatabaseProvider.Sqlite:
                services.AddDbContextWithWolverineIntegration<TagsSqliteDbContext>(
                    options => TagsSqliteDbContext.Configure(options, connectionString));
                services.AddScoped<TagsDbContext, TagsSqliteDbContext>();
                break;
            case DatabaseProvider.Npgsql:
                services.AddDbContextWithWolverineIntegration<TagsNpgsqlDbContext>(
                    options => TagsNpgsqlDbContext.Configure(options, connectionString));
                services.AddScoped<TagsDbContext, TagsNpgsqlDbContext>();
                break;
            default:
                throw new ArgumentOutOfRangeException(nameof(provider), provider, "Unknown database provider.");
        }

        services.AddScoped<ITagsRepository, TagsRepository>();
        services.AddScoped<IArticleTagUsageRepository, ArticleTagUsageRepository>();
        services.AddScoped<ITagsReadRepository, TagsReadRepository>();
        services.AddScoped<IUnitOfWork, TagsUnitOfWork>();

        return services;
    }
}
