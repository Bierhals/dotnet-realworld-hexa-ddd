using System.Threading;
using System.Threading.Tasks;
using Conduit.Articles.Application.DomainEventHandlers.ArticleDeleted;
using Conduit.Articles.Application.UnitTests.TestDoubles;
using Conduit.Articles.Domain;
using Conduit.Articles.Domain.Events;
using Shouldly;

namespace Conduit.Articles.Application.UnitTests.DomainEventHandlers.ArticleDeleted;

public class RemoveFavoritesWhenArticleDeletedTests
{
    private readonly FakeArticleFavoritesRepository _favorites = new();
    private readonly FakeUnitOfWork _unitOfWork = new();

    private Task Handle(ArticleId articleId) =>
        new RemoveFavoritesWhenArticleDeleted(_favorites, _unitOfWork)
            .Handle(new ArticleDeletedDomainEvent(articleId.Value, Revision: 2), CancellationToken.None);

    [Fact]
    public async Task The_favorites_of_a_deleted_article_are_removed()
    {
        var article = ArticleId.New();
        _favorites.Seed(article, "bob");
        _favorites.Seed(article, "carol");

        await Handle(article);

        _favorites.Favorites.ShouldBeEmpty();
        _unitOfWork.SaveCount.ShouldBe(1);
    }

    [Fact]
    public async Task The_favorites_of_other_articles_stay()
    {
        var deleted = ArticleId.New();
        var other = ArticleId.New();
        _favorites.Seed(deleted, "bob");
        _favorites.Seed(other, "bob");

        await Handle(deleted);

        _favorites.CountFor(deleted).ShouldBe(0);
        _favorites.CountFor(other).ShouldBe(1);
    }

    [Fact]
    public async Task An_event_that_is_delivered_twice_changes_nothing_the_second_time()
    {
        var article = ArticleId.New();
        _favorites.Seed(article, "bob");

        await Handle(article);
        await Handle(article);

        _favorites.Favorites.ShouldBeEmpty();
    }
}
