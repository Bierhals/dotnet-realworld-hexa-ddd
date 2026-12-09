using System;
using System.Data.Common;
using System.IO;
using System.Linq;
using System.Threading.Tasks;
using Conduit.Articles.Application;
using Conduit.Articles.Domain;
using Conduit.Articles.Domain.Events;
using Conduit.Articles.Domain.ValueObjects;
using Conduit.Articles.Infrastructure;
using Conduit.Articles.Infrastructure.Persistence;
using Conduit.Shared.Infrastructure.Messaging;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Infrastructure;
using Microsoft.EntityFrameworkCore.Storage;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Hosting;
using Microsoft.Extensions.Logging;
using Shouldly;
using Wolverine;
using Wolverine.ErrorHandling;
using Wolverine.Sqlite;
using Wolverine.Tracking;
using ArticlesUnitOfWork = Conduit.Articles.Application.IUnitOfWork;

namespace Conduit.Shared.Infrastructure.IntegrationTests;

/// <summary>
/// Covers the whole path: an article is deleted, its domain event goes through the outbox to a local
/// queue, and the module's domain event handlers remove its comments and favorites.
/// </summary>
[Collection(WolverineHostCollection.Name)]
public sealed class ArticleDeletionCleanupTests : IAsyncLifetime
{
    private static readonly UserId Author = UserId.From(Guid.NewGuid());
    private static readonly UserId Reader = UserId.From(Guid.NewGuid());

    private readonly string _databasePath =
        Path.Combine(Path.GetTempPath(), $"conduit-article-cleanup-{Guid.NewGuid():N}.db");

    private IHost _host = null!;
    private int _lastCommentNumber;

    private string ConnectionString => $"Data Source={_databasePath}";

    public async ValueTask InitializeAsync()
    {
        var builder = Host.CreateApplicationBuilder();
        builder.Logging.SetMinimumLevel(LogLevel.Warning);

        builder.Services.AddArticlesPersistence(options => options.UseSqlite(ConnectionString));
        builder.Services.AddArticlesApplication();

        // Mirrors the host's Wolverine setup.
        builder.UseWolverine(options =>
        {
            options.PersistMessagesWithSqlite(ConnectionString);
            options.MultipleHandlerBehavior = MultipleHandlerBehavior.Separated;
            options.Durability.MessageIdentity = MessageIdentity.IdAndDestination;
            options.Policies.AutoApplyTransactions();
            options.Policies.UseDurableLocalQueues();

            options.OnAnyException()
                .RetryWithCooldown(TimeSpan.Zero, TimeSpan.Zero, TimeSpan.Zero);

            options.AddDomainEventMessaging();
            options.AddArticlesMessaging(useRabbitMq: false);
        });

        _host = builder.Build();

        // Wolverine does not support in-memory SQLite for durable messaging, so the store has to
        // be a real file, and the module's tables have to exist before Wolverine starts.
        using (var scope = _host.Services.CreateScope())
        {
            CreateModuleTables(scope.ServiceProvider.GetRequiredService<ArticlesDbContext>());
        }

        await _host.StartAsync();
    }

    public async ValueTask DisposeAsync()
    {
        await _host.StopAsync();
        _host.Dispose();

        File.Delete(_databasePath);
    }

    [Fact]
    public async Task A_deleted_article_takes_its_comments_and_favorites_with_it()
    {
        var article = await PublishAsync("Dragons");
        await CommentAsync(article.Id, "nice one");
        await CommentAsync(article.Id, "even better");
        await FavoriteAsync(article.Id);

        await DeleteAsync(article.Id);

        (await CommentCountAsync(article.Id)).ShouldBe(0);
        (await FavoriteCountAsync(article.Id)).ShouldBe(0);
    }

    [Fact]
    public async Task Deleting_an_article_leaves_another_articles_comments_and_favorites_alone()
    {
        var deleted = await PublishAsync("Dragons");
        var other = await PublishAsync("More dragons");
        await CommentAsync(deleted.Id, "nice one");
        await FavoriteAsync(deleted.Id);
        await CommentAsync(other.Id, "elsewhere");
        await FavoriteAsync(other.Id);

        await DeleteAsync(deleted.Id);

        (await CommentCountAsync(other.Id)).ShouldBe(1);
        (await FavoriteCountAsync(other.Id)).ShouldBe(1);
    }

    [Fact]
    public async Task A_deletion_that_is_delivered_twice_is_handled_without_failing()
    {
        var article = await PublishAsync("Dragons");
        await CommentAsync(article.Id, "nice one");
        await FavoriteAsync(article.Id);
        var deleted = new ArticleDeletedDomainEvent(article.Id.Value, Revision: 2);

        await SendAsync(deleted);
        await SendAsync(deleted);

        (await CommentCountAsync(article.Id)).ShouldBe(0);
        (await FavoriteCountAsync(article.Id)).ShouldBe(0);
    }

    private async Task SendAsync(object message) =>
        await _host.TrackActivity().Timeout(TimeSpan.FromSeconds(30)).SendMessageAndWaitAsync(message);

    private async Task<Article> PublishAsync(string title)
    {
        var article = Article.Publish(
            Author,
            ArticleTitle.Rehydrate(title),
            ArticleDescription.Rehydrate("a description"),
            ArticleBody.Rehydrate("a body"),
            [],
            DateTime.UtcNow);

        await ChangeAsync(async scope =>
        {
            scope.GetRequiredService<IArticlesRepository>().Add(article);
            await scope.GetRequiredService<ArticlesUnitOfWork>().SaveChangesAsync(TestContext.Current.CancellationToken);
        });

        return article;
    }

    private Task CommentAsync(ArticleId articleId, string body) =>
        ChangeAsync(async scope =>
        {
            scope.GetRequiredService<ICommentsRepository>().Add(Comment.Post(
                CommentId.From(++_lastCommentNumber),
                articleId,
                Reader,
                CommentBody.Create(body).ShouldSucceed(),
                DateTime.UtcNow));
            await scope.GetRequiredService<ArticlesUnitOfWork>().SaveChangesAsync(TestContext.Current.CancellationToken);
        });

    private Task FavoriteAsync(ArticleId articleId) =>
        ChangeAsync(async scope =>
        {
            scope.GetRequiredService<IArticleFavoritesRepository>().Add(ArticleFavorite.Create(articleId, Reader));
            await scope.GetRequiredService<ArticlesUnitOfWork>().SaveChangesAsync(TestContext.Current.CancellationToken);
        });

    private Task DeleteAsync(ArticleId articleId) =>
        ChangeAsync(async scope =>
        {
            var articles = scope.GetRequiredService<IArticlesRepository>();
            var context = scope.GetRequiredService<ArticlesDbContext>();
            var article = await context.Articles.SingleAsync(a => a.Id == articleId, TestContext.Current.CancellationToken);

            article.Delete(Author).ShouldSucceed();
            articles.Remove(article);

            await scope.GetRequiredService<ArticlesUnitOfWork>().SaveChangesAsync(TestContext.Current.CancellationToken);
        });

    /// <summary>
    /// Runs a change in a scope of its own, like a request would, and returns once every message it
    /// caused has been handled. A handler that fails fails the test.
    /// </summary>
    private async Task ChangeAsync(Func<IServiceProvider, Task> change) =>
        await _host.TrackActivity().Timeout(TimeSpan.FromSeconds(30)).ExecuteAndWaitAsync((Func<IMessageContext, Task>)(async _ =>
        {
            using var scope = _host.Services.CreateScope();

            await change(scope.ServiceProvider);
        }));

    private async Task<int> CommentCountAsync(ArticleId articleId)
    {
        using var scope = _host.Services.CreateScope();
        var context = scope.ServiceProvider.GetRequiredService<ArticlesDbContext>();

        return await context.Comments.CountAsync(comment => comment.ArticleId == articleId, TestContext.Current.CancellationToken);
    }

    private async Task<int> FavoriteCountAsync(ArticleId articleId)
    {
        using var scope = _host.Services.CreateScope();
        var context = scope.ServiceProvider.GetRequiredService<ArticlesDbContext>();

        return await context.ArticleFavorites.CountAsync(favorite => favorite.ArticleId == articleId, TestContext.Current.CancellationToken);
    }

    private static void CreateModuleTables(DbContext moduleDbContext)
    {
        var creator = moduleDbContext.GetService<IRelationalDatabaseCreator>();

        if (!creator.Exists())
        {
            creator.Create();
        }

        try
        {
            creator.CreateTables();
        }
        catch (DbException)
        {
            // The module's tables already exist.
        }
    }
}
