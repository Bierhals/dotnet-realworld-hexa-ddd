using System.Linq;
using System.Threading;
using System.Threading.Tasks;
using Conduit.Articles.Application.Commands.DeleteArticle;
using Conduit.Articles.Application.UnitTests.TestDoubles;
using Conduit.Articles.Domain.Events;
using ErrorOr;
using Shouldly;

namespace Conduit.Articles.Application.UnitTests.Commands.DeleteArticle;

public class DeleteArticleHandlerTests
{
    private readonly FakeArticlesRepository _articles = new();
    private readonly FakeUnitOfWork _unitOfWork = new();

    private Task<ErrorOr<Success>> Delete(string slug, string? requester = "alice") =>
        new DeleteArticleHandler(_articles, _unitOfWork, new StubCurrentUserAccessor(requester))
            .Handle(new DeleteArticleCommand { Slug = slug }, CancellationToken.None);

    [Fact]
    public async Task Deleting_your_own_article_removes_it()
    {
        _articles.Seed();

        var result = await Delete("how-to-train-your-dragon");

        result.IsError.ShouldBeFalse();
        _articles.Articles.ShouldBeEmpty();
        _unitOfWork.SaveCount.ShouldBe(1);
    }

    [Fact]
    public async Task Deleting_an_article_announces_it_so_that_its_comments_and_favorites_can_follow()
    {
        var article = _articles.Seed();

        await Delete("how-to-train-your-dragon");

        article.DomainEvents.OfType<ArticleDeletedDomainEvent>().ShouldHaveSingleItem()
            .ArticleId.ShouldBe(article.Id.Value);
    }

    [Fact]
    public async Task An_article_you_do_not_own_cannot_be_deleted()
    {
        _articles.Seed();

        var result = await Delete("how-to-train-your-dragon", requester: "bob");

        result.IsError.ShouldBeTrue();
        result.FirstError.Type.ShouldBe(ErrorType.Forbidden);
        _articles.Articles.ShouldHaveSingleItem();
    }

    [Fact]
    public async Task Deleting_an_article_that_does_not_exist_reports_it_as_missing()
    {
        var result = await Delete("no-such-article");

        result.FirstError.Type.ShouldBe(ErrorType.NotFound);
    }
}
