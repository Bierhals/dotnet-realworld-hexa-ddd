using System;
using System.Threading;
using System.Threading.Tasks;
using Conduit.Articles.Application.DomainEventHandlers.ArticleDeleted;
using Conduit.Articles.Application.UnitTests.TestDoubles;
using Conduit.Articles.Domain;
using Conduit.Articles.Domain.Events;
using Conduit.Articles.Domain.ValueObjects;
using Shouldly;

namespace Conduit.Articles.Application.UnitTests.DomainEventHandlers.ArticleDeleted;

public class RemoveCommentsWhenArticleDeletedTests
{
    private static readonly DateTime CommentedAt = new(2026, 1, 2, 12, 0, 0, DateTimeKind.Utc);

    private readonly FakeCommentsRepository _comments = new();
    private readonly FakeUnitOfWork _unitOfWork = new();

    private Task Handle(ArticleId articleId) =>
        new RemoveCommentsWhenArticleDeleted(_comments, _unitOfWork)
            .Handle(new ArticleDeletedDomainEvent(articleId.Value, Revision: 2), CancellationToken.None);

    private void SeedComment(int number, ArticleId articleId) =>
        _comments.Seed(Comment.Post(
            CommentId.From(number),
            articleId,
            TestUsers.UserId("bob"),
            CommentBody.Create("nice one").ShouldSucceed(),
            CommentedAt));

    [Fact]
    public async Task The_comments_of_a_deleted_article_are_removed()
    {
        var article = ArticleId.New();
        SeedComment(1, article);
        SeedComment(2, article);

        await Handle(article);

        _comments.Comments.ShouldBeEmpty();
        _unitOfWork.SaveCount.ShouldBe(1);
    }

    [Fact]
    public async Task The_comments_of_other_articles_stay()
    {
        var deleted = ArticleId.New();
        var other = ArticleId.New();
        SeedComment(1, deleted);
        SeedComment(2, other);

        await Handle(deleted);

        _comments.Comments.ShouldHaveSingleItem().ArticleId.ShouldBe(other);
    }

    [Fact]
    public async Task An_event_that_is_delivered_twice_changes_nothing_the_second_time()
    {
        var article = ArticleId.New();
        SeedComment(1, article);

        await Handle(article);
        await Handle(article);

        _comments.Comments.ShouldBeEmpty();
    }
}
