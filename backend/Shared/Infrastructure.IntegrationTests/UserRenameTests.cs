using System;
using System.Collections.Generic;
using System.Data.Common;
using System.IO;
using System.Threading.Tasks;
using Conduit.Articles.Application;
using Conduit.Articles.Application.Commands.CreateArticle;
using Conduit.Articles.Application.Commands.CreateComment;
using Conduit.Articles.Application.Commands.FavoriteArticle;
using Conduit.Articles.Application.Queries.ArticleDetails;
using Conduit.Articles.Application.Queries.ArticleList;
using Conduit.Articles.Application.Queries.CommentList;
using Conduit.Articles.Domain;
using Conduit.Articles.Domain.ValueObjects;
using Conduit.Articles.Infrastructure;
using Conduit.Articles.Infrastructure.Persistence;
using Conduit.Identity.Application;
using Conduit.Identity.Application.Commands.FollowUser;
using Conduit.Identity.Application.Commands.RegisterUser;
using Conduit.Identity.Application.Commands.UpdateUser;
using Conduit.Identity.Application.Queries.CurrentUser;
using Conduit.Identity.Application.Queries.Profile;
using Conduit.Identity.Contracts.Queries;
using Conduit.Identity.Infrastructure;
using Conduit.Identity.Infrastructure.Persistence;
using Conduit.Shared.Application;
using Conduit.Shared.Application.Cqrs;
using Conduit.Shared.Application.Optional;
using Conduit.Shared.Domain;
using Conduit.Shared.Infrastructure.Messaging;
using Conduit.Shared.Infrastructure.Persistence;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Infrastructure;
using Microsoft.EntityFrameworkCore.Storage;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Hosting;
using Microsoft.Extensions.Logging;
using Shouldly;
using Wolverine;
using Wolverine.Sqlite;
using ArticlesUnitOfWork = Conduit.Articles.Application.IUnitOfWork;
using IdentityUser = Conduit.Identity.Application.Queries.CurrentUser.User;

namespace Conduit.Shared.Infrastructure.IntegrationTests;

/// <summary>
/// Articles refers to users by id, so a rename is a change to a single row in Identity and
/// everything in Articles follows on its own. Covers that path with both modules running for real,
/// over one database like in the host.
/// </summary>
[Collection(WolverineHostCollection.Name)]
public sealed class UserRenameTests : IAsyncLifetime
{
    private readonly string _databasePath =
        Path.Combine(Path.GetTempPath(), $"conduit-user-rename-{Guid.NewGuid():N}.db");

    private readonly CurrentUser _currentUser = new();
    private readonly Dictionary<string, Guid> _userIds = [];

    private IHost _host = null!;

    private string ConnectionString => $"Data Source={_databasePath}";

    public async ValueTask InitializeAsync()
    {
        var builder = Host.CreateApplicationBuilder();
        builder.Logging.SetMinimumLevel(LogLevel.Error);

        builder.Services.AddSingleton<ICurrentUserAccessor>(_currentUser);
        builder.Services.AddSingleton<ITokenGenerator, StubTokenGenerator>();
        builder.Services.AddIdentityApplication();
        builder.Services.AddIdentityPersistence(DatabaseProvider.Sqlite, ConnectionString);
        builder.Services.AddIdentitySecurity();
        builder.Services.AddArticlesApplication();
        builder.Services.AddArticlesPersistence(DatabaseProvider.Sqlite, ConnectionString);
        builder.Services.AddArticlesAdapters();

        // The units of work save through Wolverine's outbox, so Wolverine has to run.
        builder.UseWolverine(options =>
        {
            options.PersistMessagesWithSqlite(ConnectionString);
            options.AddDomainEventMessaging();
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
    public async Task After_a_rename_articles_and_comments_show_the_new_username_with_the_full_profile()
    {
        var slug = await SetUpAliceWithAnArticleAsync();

        await RenameAsync("alice", "alicia");

        var expected = new AuthorProfile("alicia", "Dragon tamer", null, Following: true);
        (await ArticleAsync(slug, viewer: "bob")).Author.ShouldBe(expected);
        (await CommentsAsync(slug, viewer: "bob")).ShouldHaveSingleItem().Author.ShouldBe(expected);
    }

    [Fact]
    public async Task After_a_rename_favorites_still_count_for_the_renamed_user()
    {
        var slug = await SetUpAliceWithAnArticleAsync();

        await RenameAsync("alice", "alicia");

        var article = await ArticleAsync(slug, viewer: "alice");
        article.Favorited.ShouldBeTrue();
        article.FavoritesCount.ShouldBe(2);
    }

    [Fact]
    public async Task After_a_rename_the_list_filters_find_the_articles_under_the_new_username_only()
    {
        var slug = await SetUpAliceWithAnArticleAsync();

        await RenameAsync("alice", "alicia");

        (await ListAsync(author: "alicia")).Articles.ShouldHaveSingleItem().Slug.ShouldBe(slug);
        (await ListAsync(favoritedBy: "alicia")).Articles.ShouldHaveSingleItem().Slug.ShouldBe(slug);
        (await ListAsync(author: "alice")).ArticlesCount.ShouldBe(0);
    }

    [Fact]
    public async Task After_a_rename_the_user_can_still_change_their_own_content_and_is_still_followed()
    {
        var slug = await SetUpAliceWithAnArticleAsync();

        await RenameAsync("alice", "alicia");

        (await ProfileAsync("alicia", viewer: "bob")).Following.ShouldBeTrue();
        SignInAs("alice");
        (await AskAsync<CurrentUserQuery, IdentityUser>(new CurrentUserQuery())).ShouldSucceed().Username.ShouldBe("alicia");
        (await HandleAsync(new FavoriteArticleCommand { Slug = slug })).ShouldSucceed();
    }

    [Fact]
    public async Task Someone_who_takes_over_the_old_username_does_not_take_over_the_content()
    {
        var slug = await SetUpAliceWithAnArticleAsync();
        await RenameAsync("alice", "alicia");

        await RegisterAsync("alice", key: "new-alice");

        (await ArticleAsync(slug, viewer: "bob")).Author.Username.ShouldBe("alicia");
        (await ListAsync(author: "alice")).ArticlesCount.ShouldBe(0);
    }

    [Fact]
    public async Task An_article_whose_author_has_no_account_stays_readable_under_a_placeholder_name()
    {
        var slug = await PublishAsAnUnknownAuthorAsync();

        var article = await ArticleAsync(slug, viewer: null);

        article.Author.ShouldBe(new AuthorProfile(ProfileDto.UnknownUsername, null, null, false));
    }

    /// <summary>
    /// Alice writes an article, comments on it and favorites it; Bob follows Alice and favorites it
    /// too.
    /// </summary>
    private async Task<string> SetUpAliceWithAnArticleAsync()
    {
        await RegisterAsync("alice");
        await RegisterAsync("bob");

        SignInAs("alice");
        (await HandleAsync(new UpdateUserCommand { Bio = new Optional<string?>("Dragon tamer") })).ShouldSucceed();
        var slug = (await HandleAsync<CreateArticleCommand, string>(
            new CreateArticleCommand { Title = "Training dragons", Description = "How to", Body = "Carefully." })).ShouldSucceed();
        (await HandleAsync<CreateCommentCommand, CommentReadModel>(new CreateCommentCommand { Slug = slug, Body = "First!" })).ShouldSucceed();
        (await HandleAsync(new FavoriteArticleCommand { Slug = slug })).ShouldSucceed();

        SignInAs("bob");
        (await HandleAsync(new FollowUserCommand { Username = "alice" })).ShouldSucceed();
        (await HandleAsync(new FavoriteArticleCommand { Slug = slug })).ShouldSucceed();

        return slug;
    }

    /// <param name="key">How the test refers to the user later; their username unless given.</param>
    private async Task RegisterAsync(string username, string? key = null)
    {
        var result = await HandleAsync<RegisterUserCommand, Guid>(new RegisterUserCommand
        {
            Username = username,
            Email = $"{key ?? username}@example.com",
            Password = "s3cret!",
        });

        result.ShouldSucceed();
        _userIds[key ?? username] = result.ShouldSucceed();
    }

    private async Task RenameAsync(string user, string newUsername)
    {
        SignInAs(user);

        (await HandleAsync(new UpdateUserCommand { Username = new Optional<string>(newUsername) })).ShouldSucceed();
    }

    private async Task<string> PublishAsAnUnknownAuthorAsync()
    {
        using var scope = _host.Services.CreateScope();
        var article = Article.Publish(
            UserId.From(Guid.NewGuid()),
            ArticleTitle.Rehydrate("Orphaned"),
            ArticleDescription.Rehydrate("a description"),
            ArticleBody.Rehydrate("a body"),
            [],
            DateTime.UtcNow);

        scope.ServiceProvider.GetRequiredService<IArticlesRepository>().Add(article);
        await scope.ServiceProvider.GetRequiredService<ArticlesUnitOfWork>().SaveChangesAsync(TestContext.Current.CancellationToken);

        return article.Slug.Value;
    }

    private void SignInAs(string? user) => _currentUser.UserId = user is null ? null : _userIds[user];

    private async Task<Result<Success>> HandleAsync<TCommand>(TCommand command)
        where TCommand : ICommand
    {
        using var scope = _host.Services.CreateScope();

        return await scope.ServiceProvider.GetRequiredService<ICommandHandler<TCommand>>()
            .Handle(command, TestContext.Current.CancellationToken);
    }

    private async Task<Result<TResult>> HandleAsync<TCommand, TResult>(TCommand command)
        where TCommand : ICommand<TResult>
    {
        using var scope = _host.Services.CreateScope();

        return await scope.ServiceProvider.GetRequiredService<ICommandHandler<TCommand, TResult>>()
            .Handle(command, TestContext.Current.CancellationToken);
    }

    private async Task<TResult> QueryAsync<TQuery, TResult>(TQuery query, string? viewer)
        where TQuery : IQuery<TResult>
    {
        SignInAs(viewer);
        using var scope = _host.Services.CreateScope();

        var result = await scope.ServiceProvider.GetRequiredService<IQueryHandler<TQuery, TResult>>()
            .Handle(query, TestContext.Current.CancellationToken);

        result.ShouldSucceed();
        return result.ShouldSucceed();
    }

    private Task<ArticleReadModel> ArticleAsync(string slug, string? viewer) =>
        QueryAsync<ArticleDetailsQuery, ArticleReadModel>(new ArticleDetailsQuery { Slug = slug }, viewer);

    private Task<IReadOnlyCollection<CommentReadModel>> CommentsAsync(string slug, string viewer) =>
        QueryAsync<CommentListQuery, IReadOnlyCollection<CommentReadModel>>(new CommentListQuery { Slug = slug }, viewer);

    private Task<ArticleListReadModel> ListAsync(string? author = null, string? favoritedBy = null) =>
        QueryAsync<ArticleListQuery, ArticleListReadModel>(
            new ArticleListQuery { Author = author, FavoritedBy = favoritedBy, Limit = 20, Offset = 0 },
            viewer: null);

    private Task<Profile> ProfileAsync(string username, string viewer) =>
        QueryAsync<ProfileQuery, Profile>(new ProfileQuery { Username = username }, viewer);

    private async Task<Result<TResult>> AskAsync<TQuery, TResult>(TQuery query)
        where TQuery : IQuery<TResult>
    {
        using var scope = _host.Services.CreateScope();

        return await scope.ServiceProvider.GetRequiredService<IQueryHandler<TQuery, TResult>>()
            .Handle(query, TestContext.Current.CancellationToken);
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

    /// <summary>
    /// Stands in for the signed-in user of a request.
    /// </summary>
    private sealed class CurrentUser : ICurrentUserAccessor
    {
        public Guid? UserId { get; set; }

        public Guid? GetCurrentUserId() => UserId;
    }

    private sealed class StubTokenGenerator : ITokenGenerator
    {
        public string CreateToken(Guid userId) => $"token-for-{userId}";
    }
}
