using System;
using Conduit.Articles.Application;
using Conduit.Articles.Domain;
using Conduit.Articles.Infrastructure.Persistence;
using Conduit.Articles.Infrastructure.Persistence.CommentNumbers;
using Conduit.Shared.Infrastructure.Persistence;
using Microsoft.Extensions.DependencyInjection;
using Wolverine.EntityFrameworkCore;

namespace Conduit.Articles.Infrastructure;

public static class ArticlesPersistenceServiceCollectionExtensions
{
    public static IServiceCollection AddArticlesPersistence(
        this IServiceCollection services,
        DatabaseProvider provider,
        string connectionString)
    {
        // Registers the context and wires Wolverine's outbox into it, so that integration events
        // can be staged in the same transaction as the article change they announce.
        //
        // Always inject the abstract type: the provider-specific type would be a second instance.
        // Forwarding with a lambda would avoid that, but Wolverine's code generation rejects it.
        switch (provider)
        {
            case DatabaseProvider.Sqlite:
                services.AddDbContextWithWolverineIntegration<ArticlesSqliteDbContext>(
                    options => ArticlesSqliteDbContext.Configure(options, connectionString));
                services.AddScoped<ArticlesDbContext, ArticlesSqliteDbContext>();
                services.AddScoped<ICommentNumberGenerator, CounterTableCommentNumberGenerator>();
                break;
            case DatabaseProvider.Npgsql:
                services.AddDbContextWithWolverineIntegration<ArticlesNpgsqlDbContext>(
                    options => ArticlesNpgsqlDbContext.Configure(options, connectionString));
                services.AddScoped<ArticlesDbContext, ArticlesNpgsqlDbContext>();
                services.AddScoped<ICommentNumberGenerator, SequenceCommentNumberGenerator>();
                break;
            default:
                throw new ArgumentOutOfRangeException(nameof(provider), provider, "Unknown database provider.");
        }

        services.AddScoped<IArticlesRepository, ArticlesRepository>();
        services.AddScoped<ICommentsRepository, CommentsRepository>();
        services.AddScoped<IArticleFavoritesRepository, ArticleFavoritesRepository>();
        services.AddScoped<IArticlesReadRepository, ArticlesReadRepository>();
        services.AddScoped<IUnitOfWork, ArticlesUnitOfWork>();

        return services;
    }
}
