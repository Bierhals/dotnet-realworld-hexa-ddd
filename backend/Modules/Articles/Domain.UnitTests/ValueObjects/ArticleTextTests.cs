using Conduit.Articles.Domain.ValueObjects;
using Conduit.Shared.Domain;
using Shouldly;

namespace Conduit.Articles.Domain.UnitTests.ValueObjects;

public class ArticleTextTests
{
    [Fact]
    public void A_title_is_trimmed_before_it_is_stored()
    {
        ArticleTitle.Create("  How to train  ").ShouldSucceed().Value.ShouldBe("How to train");
    }

    [Theory]
    [InlineData("")]
    [InlineData("   ")]
    public void An_article_needs_a_title(string title)
    {
        var result = ArticleTitle.Create(title);

        result.ShouldFail().ShouldBeOfType<ValidationError>();
    }

    [Fact]
    public void A_title_that_exceeds_the_column_length_is_rejected()
    {
        ArticleTitle.Create(new string('a', 256)).ShouldFail();
    }

    [Theory]
    [InlineData("")]
    [InlineData("   ")]
    public void An_article_needs_a_description(string description)
    {
        ArticleDescription.Create(description).ShouldFail();
    }

    [Theory]
    [InlineData("")]
    [InlineData("   ")]
    public void An_article_needs_a_body(string body)
    {
        ArticleBody.Create(body).ShouldFail();
    }

    [Theory]
    [InlineData("")]
    [InlineData("   ")]
    public void A_comment_needs_a_body(string body)
    {
        CommentBody.Create(body).ShouldFail();
    }

    [Fact]
    public void A_tag_name_is_trimmed_and_must_not_be_empty()
    {
        TagName.Create("  dragons ").ShouldSucceed().Value.ShouldBe("dragons");
        TagName.Create("   ").ShouldFail();
        TagName.Create(new string('a', 65)).ShouldFail();
    }

    [Fact]
    public void Two_tag_names_with_the_same_text_are_the_same_tag()
    {
        TagName.Create("dragons").ShouldSucceed().ShouldBe(TagName.Create("dragons").ShouldSucceed());
    }
}
