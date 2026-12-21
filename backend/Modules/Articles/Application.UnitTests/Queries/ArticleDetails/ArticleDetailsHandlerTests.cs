using System.Threading;
using System.Threading.Tasks;
using Conduit.Articles.Application.Queries.ArticleDetails;
using Conduit.Articles.Application.UnitTests.TestDoubles;
using Conduit.Shared.Domain;
using Shouldly;

namespace Conduit.Articles.Application.UnitTests.Queries.ArticleDetails;

public class ArticleDetailsHandlerTests
{
    private readonly FakeArticlesReadRepository _articles = new();
    private readonly FakeProfileReader _profiles = new();

    private Task<Result<ArticleReadModel>> Details(string slug, string? viewer = null) =>
        new ArticleDetailsHandler(_articles, _profiles, new StubCurrentUserAccessor(viewer))
            .Handle(new ArticleDetailsQuery { Slug = slug }, CancellationToken.None);

    [Fact]
    public async Task An_article_is_returned_with_its_author_profile_filled_in()
    {
        _articles.Seed("how-to-train-your-dragon", "alice", ["dragons"]);
        _profiles.Seed("alice", bio: "I write", image: "alice.png");

        var result = await Details("how-to-train-your-dragon");

        result.ShouldSucceed().Slug.ShouldBe("how-to-train-your-dragon");
        result.ShouldSucceed().TagList.ShouldHaveSingleItem().ShouldBe("dragons");
        result.ShouldSucceed().Author.Username.ShouldBe("alice");
        result.ShouldSucceed().Author.Bio.ShouldBe("I write");
        result.ShouldSucceed().Author.Image.ShouldBe("alice.png");
    }

    [Fact]
    public async Task An_article_whose_author_has_no_profile_is_still_readable()
    {
        _articles.Seed("how-to-train-your-dragon", "ghost");

        var result = await Details("how-to-train-your-dragon");

        result.ShouldSucceed().Author.ShouldBe(FakeProfileReader.Unknown);
        result.ShouldSucceed().Author.Bio.ShouldBeNull();
        result.ShouldSucceed().Author.Following.ShouldBeFalse();
    }

    [Fact]
    public async Task An_article_counts_as_favorited_only_for_the_reader_who_favorited_it()
    {
        _articles.Seed("how-to-train-your-dragon", "alice", favoritedBy: ["bob"]);
        _profiles.Seed("alice");

        (await Details("how-to-train-your-dragon", viewer: "bob")).ShouldSucceed().Favorited.ShouldBeTrue();
        (await Details("how-to-train-your-dragon", viewer: "carol")).ShouldSucceed().Favorited.ShouldBeFalse();
        (await Details("how-to-train-your-dragon")).ShouldSucceed().FavoritesCount.ShouldBe(1);
    }

    [Fact]
    public async Task A_reader_sees_whether_they_follow_the_author()
    {
        _articles.Seed("how-to-train-your-dragon", "alice");
        _profiles.Seed("alice");
        _profiles.Follows("bob", "alice");

        (await Details("how-to-train-your-dragon", viewer: "bob")).ShouldSucceed().Author.Following.ShouldBeTrue();
        (await Details("how-to-train-your-dragon", viewer: "carol")).ShouldSucceed().Author.Following.ShouldBeFalse();
    }

    [Fact]
    public async Task An_article_that_does_not_exist_is_reported_as_missing()
    {
        var result = await Details("no-such-article");

        result.ShouldFail().ShouldBeOfType<NotFoundError>();
    }
}
