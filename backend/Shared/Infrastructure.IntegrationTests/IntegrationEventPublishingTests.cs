using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Threading;
using System.Threading.Tasks;
using Conduit.Articles.Contracts.Events;
using Conduit.Articles.Domain;
using Conduit.Articles.Domain.ValueObjects;
using Conduit.Articles.Infrastructure.Messaging;
using Conduit.Articles.Infrastructure.Persistence;
using Conduit.Shared.Application.DomainEvents;
using Conduit.Shared.Infrastructure.Messaging;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Hosting;
using Microsoft.Extensions.Logging;
using Shouldly;
using Wolverine;
using Wolverine.EntityFrameworkCore;
using Wolverine.ErrorHandling;
using Wolverine.Sqlite;
using Wolverine.Tracking;

namespace Conduit.Shared.Infrastructure.IntegrationTests;

/// <summary>
/// Covers the path every module takes when it saves an aggregate: the domain events it raised are
/// translated into integration events, which are committed together with the change and then
/// delivered to their handlers out of band. A domain event without a handler stays in memory.
/// </summary>
[Collection(WolverineHostCollection.Name)]
public sealed class IntegrationEventPublishingTests : IAsyncLifetime
{
    // Wolverine does not support in-memory SQLite for durable messaging, so the store has to be a
    // real file.
    private readonly string _databasePath =
        Path.Combine(Path.GetTempPath(), $"conduit-tests-{Guid.NewGuid():N}.db");

    private IHost _host = null!;

    private string ConnectionString => $"Data Source={_databasePath}";

    public async ValueTask InitializeAsync()
    {
        var builder = Host.CreateApplicationBuilder();
        builder.Logging.SetMinimumLevel(LogLevel.Warning);

        builder.Services.AddDbContextWithWolverineIntegration<ArticlesSqliteDbContext>(
            options => ArticlesSqliteDbContext.Configure(options, ConnectionString));
        builder.Services.AddScoped<ArticlesDbContext, ArticlesSqliteDbContext>();

        builder.UseWolverine(options =>
        {
            options.PersistMessagesWithSqlite(ConnectionString);
            options.Durability.MessageIdentity = MessageIdentity.IdAndDestination;
            options.Policies.AutoApplyTransactions();
            options.Policies.UseDurableLocalQueues();

            // Mirrors the host's retry policy, with no cooldown so the tests stay fast.
            options.OnAnyException()
                .RetryWithCooldown(TimeSpan.Zero, TimeSpan.Zero, TimeSpan.Zero);

            // Only the recorder, registered explicitly. Its name does not follow Wolverine's handler
            // conventions on purpose, so the other hosts of this test assembly don't pick it up.
            options.Discovery.DisableConventionalDiscovery();
            options.Discovery.IncludeType<ArticlePublishedRecorder>();
        });

        _host = builder.Build();

        // The schema has to exist before Wolverine starts: it provisions its own tables on startup
        // and EnsureCreated skips a database that already has any table in it.
        using (var scope = _host.Services.CreateScope())
        {
            await scope.ServiceProvider.GetRequiredService<ArticlesDbContext>().Database.EnsureCreatedAsync();
        }

        await _host.StartAsync();

        ArticlePublishedRecorder.Reset();
    }

    public async ValueTask DisposeAsync()
    {
        await _host.StopAsync();
        _host.Dispose();

        File.Delete(_databasePath);
    }

    [Fact]
    public async Task Saving_an_aggregate_delivers_the_integration_event_translated_from_its_domain_event()
    {
        // Arrange
        var article = ArticleBuilder.Published("A durable article");

        // Act
        await _host.TrackActivity().ExecuteAndWaitAsync(_ => SaveAsync(article));

        // Assert
        var handled = ArticlePublishedRecorder.Handled.ShouldHaveSingleItem();
        handled.Article.Id.ShouldBe(article.Id.Value);
        handled.Article.Title.ShouldBe("A durable article");
    }

    [Fact]
    public async Task Domain_events_never_become_messages()
    {
        // Arrange - one domain event with a translation and one without
        var article = ArticleBuilder.Published("Stays in memory");
        var favorite = ArticleFavorite.Create(article.Id, UserId.From(Guid.NewGuid()));

        // Act
        var session = await _host.TrackActivity().ExecuteAndWaitAsync(_ => SaveAsync(article, favorite));

        // Assert - the only message that went out is the integration event
        var messages = session.AllRecordsInOrder()
            .Select(record => record.Message)
            .Where(message => message is not null)
            .Distinct()
            .ToArray();

        messages.ShouldHaveSingleItem().ShouldBeOfType<ArticlePublished>();
    }

    [Fact]
    public async Task A_domain_event_without_translation_is_saved_but_publishes_nothing()
    {
        // Arrange
        var article = ArticleBuilder.Published("Favorited quietly");
        await _host.TrackActivity().ExecuteAndWaitAsync(_ => SaveAsync(article));
        var favorite = ArticleFavorite.Create(article.Id, UserId.From(Guid.NewGuid()));

        // Act
        var session = await _host.TrackActivity().ExecuteAndWaitAsync(_ => SaveAsync(favorite));

        // Assert
        session.AllRecordsInOrder().ShouldBeEmpty();
        favorite.DomainEvents.ShouldBeEmpty();

        using var scope = _host.Services.CreateScope();
        var context = scope.ServiceProvider.GetRequiredService<ArticlesDbContext>();
        (await context.ArticleFavorites.AnyAsync(f => f.Id == favorite.Id, TestContext.Current.CancellationToken))
            .ShouldBeTrue();
    }

    [Fact]
    public async Task An_aggregate_forgets_its_domain_events_once_they_have_been_translated()
    {
        // Arrange
        var article = ArticleBuilder.Published("Published exactly once");
        await _host.TrackActivity().ExecuteAndWaitAsync(_ => SaveAsync(article));

        // Act - save the very same instance a second time. Had the publishing path not cleared
        // its events, they would go out again here.
        await _host.TrackActivity().ExecuteAndWaitAsync(_ => UpdateAsync(article));

        // Assert
        ArticlePublishedRecorder.Handled.Count.ShouldBe(1);
    }

    [Fact]
    public async Task A_save_that_fails_delivers_no_integration_event()
    {
        // Arrange - make the write fail for a reason the aggregate knows nothing about. Dropping
        // the table is blunt, but it is the failure the guarantee is about: the change did not
        // reach the database, so the event announcing it must not reach a handler either.
        using (var scope = _host.Services.CreateScope())
        {
            var context = scope.ServiceProvider.GetRequiredService<ArticlesDbContext>();
            await context.Database.ExecuteSqlRawAsync(
                "DROP TABLE Articles", TestContext.Current.CancellationToken);
        }

        var article = ArticleBuilder.Published("Never written");

        // Act
        var save = async () => await SaveAsync(article);

        // Assert - no partial outcome
        await save.ShouldThrowAsync<DbUpdateException>();
        ArticlePublishedRecorder.Handled.ShouldBeEmpty();
    }

    [Fact]
    public async Task A_failing_handler_leaves_the_aggregate_change_committed_and_is_retried()
    {
        // Arrange
        ArticlePublishedRecorder.FailUntilAttempt = 2;
        var article = ArticleBuilder.Published("Retried but committed");

        // Act
        await _host.TrackActivity()
            .DoNotAssertOnExceptionsDetected()
            .ExecuteAndWaitAsync(_ => SaveAsync(article));

        // Assert - the handler failed once and ran again, while the article stayed committed
        ArticlePublishedRecorder.Attempts.ShouldBeGreaterThanOrEqualTo(2);
        ArticlePublishedRecorder.Handled.ShouldHaveSingleItem();

        using var scope = _host.Services.CreateScope();
        var context = scope.ServiceProvider.GetRequiredService<ArticlesDbContext>();
        (await context.Articles.AnyAsync(a => a.Id == article.Id, TestContext.Current.CancellationToken))
            .ShouldBeTrue();
    }

    private async Task SaveAsync(params object[] aggregates)
    {
        using var scope = _host.Services.CreateScope();
        var context = scope.ServiceProvider.GetRequiredService<ArticlesDbContext>();
        context.AddRange(aggregates);

        await PublishAsync(scope, context);
    }

    private async Task UpdateAsync(Article article)
    {
        using var scope = _host.Services.CreateScope();
        var context = scope.ServiceProvider.GetRequiredService<ArticlesDbContext>();
        context.Articles.Update(article);

        await PublishAsync(scope, context);
    }

    private static Task PublishAsync(IServiceScope scope, ArticlesDbContext context)
    {
        var outbox = scope.ServiceProvider.GetRequiredService<IDbContextOutbox<ArticlesDbContext>>();
        var logger = scope.ServiceProvider.GetRequiredService<ILogger<IntegrationEventPublishingTests>>();

        return outbox.SaveChangesAndPublishEventsAsync(
            context, ArticlesIntegrationEventTranslator.Translate, new DomainEventHandlerRegistry([]), logger, TestContext.Current.CancellationToken);
    }
}

internal static class ArticleBuilder
{
    public static Article Published(string title) =>
        Article.Publish(
            UserId.From(Guid.NewGuid()),
            ArticleTitle.Rehydrate(title),
            ArticleDescription.Rehydrate("a description"),
            ArticleBody.Rehydrate("a body"),
            [],
            DateTime.UtcNow);
}

/// <summary>
/// Records what it was handed. A fake rather than a mock: the assertions are about which events
/// arrived, not about how the handler was called.
/// </summary>
public sealed class ArticlePublishedRecorder
{
    private static int _attempts;

    public static List<ArticlePublished> Handled { get; } = [];

    public static int Attempts => _attempts;

    /// <summary>Number of the first attempt that should succeed; 0 means "never fail".</summary>
    public static int FailUntilAttempt { get; set; }

    public static void Reset()
    {
        Handled.Clear();
        _attempts = 0;
        FailUntilAttempt = 0;
    }

    public void Handle(ArticlePublished message)
    {
        var attempt = Interlocked.Increment(ref _attempts);

        if (attempt < FailUntilAttempt)
        {
            throw new InvalidOperationException($"Deliberate failure on attempt {attempt}.");
        }

        lock (Handled)
        {
            Handled.Add(message);
        }
    }
}
