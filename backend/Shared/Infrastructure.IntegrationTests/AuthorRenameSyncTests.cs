using System;
using System.Collections.Generic;
using System.Data.Common;
using System.IO;
using System.Linq;
using System.Threading.Tasks;
using Conduit.Articles.Application;
using Conduit.Articles.Application.Commands.CreateArticle;
using Conduit.Articles.Application.Commands.CreateComment;
using Conduit.Articles.Application.Commands.FavoriteArticle;
using Conduit.Articles.Application.Queries.ArticleDetails;
using Conduit.Articles.Application.Queries.CommentList;
using Conduit.Articles.Infrastructure;
using Conduit.Articles.Infrastructure.Persistence;
using Conduit.Identity.Application;
using Conduit.Identity.Application.Commands.FollowUser;
using Conduit.Identity.Application.Commands.RegisterUser;
using Conduit.Identity.Application.Commands.UpdateUser;
using Conduit.Identity.Application.Queries.Profile;
using Conduit.Identity.Contracts.Events;
using Conduit.Identity.Infrastructure;
using Conduit.Identity.Infrastructure.Persistence;
using Conduit.Shared.Application;
using Conduit.Shared.Application.Cqrs;
using Conduit.Shared.Application.Optional;
using ErrorOr;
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

namespace Conduit.Shared.Infrastructure.IntegrationTests;

/// <summary>
/// Covers the whole path that keeps the usernames stored by the Articles module in step with the
/// accounts in the Identity module: a user renames themselves, Identity's domain event is
/// translated into an integration event, and Articles moves everything stored under the previous
/// username to the new one. Both modules run for real, over one database like in the host.
/// </summary>
[Collection(WolverineHostCollection.Name)]
public sealed class AuthorRenameSyncTests : IAsyncLifetime
{
    private readonly string _databasePath =
        Path.Combine(Path.GetTempPath(), $"conduit-author-rename-{Guid.NewGuid():N}.db");

    private readonly CurrentUser _currentUser = new();

    private IHost _host = null!;

    private string ConnectionString => $"Data Source={_databasePath}";

    public async ValueTask InitializeAsync()
    {
        var builder = Host.CreateApplicationBuilder();
        builder.Logging.SetMinimumLevel(LogLevel.Warning);

        builder.Services.AddSingleton<ICurrentUserAccessor>(_currentUser);
        builder.Services.AddIdentityApplication();
        builder.Services.AddIdentityPersistence(options => options.UseSqlite(ConnectionString));
        builder.Services.AddIdentitySecurity();
        builder.Services.AddArticlesApplication();
        builder.Services.AddArticlesPersistence(options => options.UseSqlite(ConnectionString));
        builder.Services.AddArticlesAdapters();

        // Mirrors the host's Wolverine setup - the settings that decide whether a handler can be
        // compiled and how it is wrapped are part of what this test is about.
        builder.UseWolverine(options =>
        {
            options.PersistMessagesWithSqlite(ConnectionString);
            options.MultipleHandlerBehavior = MultipleHandlerBehavior.Separated;
            options.Durability.MessageIdentity = MessageIdentity.IdAndDestination;
            options.Policies.AutoApplyTransactions();
            options.Policies.UseDurableLocalQueues();

            options.OnAnyException()
                .RetryWithCooldown(TimeSpan.Zero, TimeSpan.Zero, TimeSpan.Zero);

            options.AddIdentityMessaging(useRabbitMq: false)
                .AddArticlesMessaging(useRabbitMq: false);
        });

        _host = builder.Build();

        // Wolverine does not support in-memory SQLite for durable messaging, so the store has to
        // be a real file, and its tables have to exist before Wolverine starts.
        using (var scope = _host.Services.CreateScope())
        {
            CreateModuleTables(scope.ServiceProvider.GetRequiredService<IdentityDbContext>());
            var articlesDbContext = scope.ServiceProvider.GetRequiredService<ArticlesDbContext>();
            CreateModuleTables(articlesDbContext);
            ArticlesInfrastructureInitializer.EnsureCommentNumbersReady(articlesDbContext);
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
    public async Task After_a_rename_the_articles_comments_and_favorites_of_the_user_carry_the_new_username()
    {
        var slug = await SetUpAliceWithAnArticleAsync();

        await RenameAsync("alice", "alicia");

        var stored = await StoredUsernamesAsync();
        stored.Authors.ShouldBe(["alicia"]);
        stored.CommentAuthors.ShouldBe(["alicia"]);
        stored.Favoriters.ShouldBe(["alicia", "bob"], ignoreOrder: true);
        (await ArticleAsync(slug, viewer: "alicia")).Favorited.ShouldBeTrue();
    }

    [Fact]
    public async Task After_a_rename_the_author_still_resolves_to_the_full_profile()
    {
        var slug = await SetUpAliceWithAnArticleAsync();

        await RenameAsync("alice", "alicia");

        var article = await ArticleAsync(slug, viewer: "bob");
        article.Author.ShouldBe(new AuthorProfile("alicia", "Dragon tamer", null, Following: true));
        article.FavoritesCount.ShouldBe(2);
        var comment = (await CommentsAsync(slug, viewer: "bob")).ShouldHaveSingleItem();
        comment.Author.ShouldBe(new AuthorProfile("alicia", "Dragon tamer", null, Following: true));
    }

    [Fact]
    public async Task A_rename_leaves_follow_relationships_intact_because_they_refer_to_user_ids()
    {
        await SetUpAliceWithAnArticleAsync();

        await RenameAsync("alice", "alicia");

        (await ProfileAsync("alicia", viewer: "bob")).Following.ShouldBeTrue();
    }

    [Fact]
    public async Task A_rename_that_is_delivered_twice_changes_nothing_the_second_time()
    {
        var slug = await SetUpAliceWithAnArticleAsync();
        await RenameAsync("alice", "alicia");

        await SendAsync(new UsernameChanged("alice", "alicia"));

        var stored = await StoredUsernamesAsync();
        stored.Authors.ShouldBe(["alicia"]);
        stored.CommentAuthors.ShouldBe(["alicia"]);
        (await ArticleAsync(slug, viewer: "bob")).Author.Username.ShouldBe("alicia");
    }

    [Fact]
    public async Task A_rename_leaves_the_content_of_other_users_alone()
    {
        var slug = await SetUpAliceWithAnArticleAsync();

        await RenameAsync("alice", "alicia");

        (await StoredUsernamesAsync()).Favoriters.ShouldContain("bob");
        (await ArticleAsync(slug, viewer: "bob")).Favorited.ShouldBeTrue();
    }

    [Fact]
    public async Task The_given_up_username_cannot_be_registered_by_someone_else_right_away()
    {
        await RegisterAsync("alice");
        await RenameAsync("alice", "alicia");

        var result = await HandleAsync<RegisterUserCommand, string>(
            new RegisterUserCommand { Username = "alice", Email = "mallory@example.com", Password = "s3cret!" });

        result.IsError.ShouldBeTrue();
        result.FirstError.Code.ShouldBe("User.UsernameRecentlyReleased");
    }

    [Fact]
    public async Task A_second_rename_within_the_lock_period_is_rejected()
    {
        await RegisterAsync("alice");
        await RenameAsync("alice", "alicia");

        _currentUser.Username = "alicia";
        var result = await HandleAsync(new UpdateUserCommand { Username = new Optional<string>("ali") });

        result.IsError.ShouldBeTrue();
        result.FirstError.Code.ShouldBe("User.UsernameChangedTooRecently");
    }

    /// <summary>
    /// Alice writes an article, comments on it and favorites it; Bob follows Alice and favorites it
    /// too, so the rename has to pick out Alice's rows from Bob's.
    /// </summary>
    private async Task<string> SetUpAliceWithAnArticleAsync()
    {
        await RegisterAsync("alice");
        await RegisterAsync("bob");

        _currentUser.Username = "alice";
        (await HandleAsync(new UpdateUserCommand { Bio = new Optional<string?>("Dragon tamer") })).IsError.ShouldBeFalse();
        var slug = (await HandleAsync<CreateArticleCommand, string>(
            new CreateArticleCommand { Title = "Training dragons", Description = "How to", Body = "Carefully." })).Value;
        (await HandleAsync<CreateCommentCommand, CommentReadModel>(new CreateCommentCommand { Slug = slug, Body = "First!" })).IsError.ShouldBeFalse();
        (await HandleAsync(new FavoriteArticleCommand { Slug = slug })).IsError.ShouldBeFalse();

        _currentUser.Username = "bob";
        (await HandleAsync(new FollowUserCommand { Username = "alice" })).IsError.ShouldBeFalse();
        (await HandleAsync(new FavoriteArticleCommand { Slug = slug })).IsError.ShouldBeFalse();

        return slug;
    }

    private async Task RegisterAsync(string username) =>
        (await HandleAsync<RegisterUserCommand, string>(new RegisterUserCommand
        {
            Username = username,
            Email = $"{username}@example.com",
            Password = "s3cret!",
        })).IsError.ShouldBeFalse();

    /// <summary>
    /// Renames like the endpoint would, and returns once the integration event it caused has been
    /// handled by the Articles module. A handler that fails fails the test.
    /// </summary>
    private async Task RenameAsync(string currentUsername, string newUsername)
    {
        _currentUser.Username = currentUsername;

        await _host.TrackActivity().Timeout(TimeSpan.FromSeconds(30)).ExecuteAndWaitAsync((Func<IMessageContext, Task>)(async _ =>
            (await HandleAsync(new UpdateUserCommand { Username = new Optional<string>(newUsername) })).IsError.ShouldBeFalse()));
    }

    private async Task SendAsync(object message) =>
        await _host.TrackActivity().Timeout(TimeSpan.FromSeconds(30)).SendMessageAndWaitAsync(message);

    private async Task<ErrorOr<Success>> HandleAsync<TCommand>(TCommand command)
        where TCommand : ICommand
    {
        using var scope = _host.Services.CreateScope();

        return await scope.ServiceProvider.GetRequiredService<ICommandHandler<TCommand>>()
            .Handle(command, TestContext.Current.CancellationToken);
    }

    private async Task<ErrorOr<TResult>> HandleAsync<TCommand, TResult>(TCommand command)
        where TCommand : ICommand<TResult>
    {
        using var scope = _host.Services.CreateScope();

        return await scope.ServiceProvider.GetRequiredService<ICommandHandler<TCommand, TResult>>()
            .Handle(command, TestContext.Current.CancellationToken);
    }

    private async Task<TResult> QueryAsync<TQuery, TResult>(TQuery query, string viewer)
        where TQuery : IQuery<TResult>
    {
        _currentUser.Username = viewer;
        using var scope = _host.Services.CreateScope();

        var result = await scope.ServiceProvider.GetRequiredService<IQueryHandler<TQuery, TResult>>()
            .Handle(query, TestContext.Current.CancellationToken);

        result.IsError.ShouldBeFalse();
        return result.Value;
    }

    private Task<ArticleReadModel> ArticleAsync(string slug, string viewer) =>
        QueryAsync<ArticleDetailsQuery, ArticleReadModel>(new ArticleDetailsQuery { Slug = slug }, viewer);

    private Task<IReadOnlyCollection<CommentReadModel>> CommentsAsync(string slug, string viewer) =>
        QueryAsync<CommentListQuery, IReadOnlyCollection<CommentReadModel>>(new CommentListQuery { Slug = slug }, viewer);

    private Task<Profile> ProfileAsync(string username, string viewer) =>
        QueryAsync<ProfileQuery, Profile>(new ProfileQuery { Username = username }, viewer);

    private async Task<StoredUsernames> StoredUsernamesAsync()
    {
        using var scope = _host.Services.CreateScope();
        var context = scope.ServiceProvider.GetRequiredService<ArticlesDbContext>();
        var ct = TestContext.Current.CancellationToken;

        var authors = await context.Articles.AsNoTracking().Select(article => article.Author).ToListAsync(ct);
        var commentAuthors = await context.Comments.AsNoTracking().Select(comment => comment.Author).ToListAsync(ct);
        var favoriters = await context.ArticleFavorites.AsNoTracking().Select(favorite => favorite.Username).ToListAsync(ct);

        return new StoredUsernames(
            [.. authors.Select(username => username.Value)],
            [.. commentAuthors.Select(username => username.Value)],
            [.. favoriters.Select(username => username.Value)]);
    }

    // The same guard the host uses: whichever module runs first creates the database, and each one
    // creates its own tables unless they exist already.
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

    private sealed record StoredUsernames(string[] Authors, string[] CommentAuthors, string[] Favoriters);

    /// <summary>
    /// Stands in for the signed-in user of a request.
    /// </summary>
    private sealed class CurrentUser : ICurrentUserAccessor
    {
        public string? Username { get; set; }

        public string? GetCurrentUsername() => Username;
    }
}
