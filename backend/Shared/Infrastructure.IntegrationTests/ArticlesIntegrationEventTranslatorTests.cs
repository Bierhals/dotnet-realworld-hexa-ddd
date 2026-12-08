using System;
using Conduit.Articles.Contracts.Events;
using Conduit.Articles.Domain.Events;
using Conduit.Articles.Infrastructure.Messaging;
using Conduit.Shared.Domain;
using Shouldly;

namespace Conduit.Shared.Infrastructure.IntegrationTests;

/// <summary>
/// A plain unit test without a host. It lives in this project because Articles has no test project
/// for its Infrastructure layer, and this one already covers the module's messaging end to end.
/// </summary>
public sealed class ArticlesIntegrationEventTranslatorTests
{
    private static readonly ArticleState State = new(
        Guid.NewGuid(),
        Revision: 3,
        Slug: "dragons",
        Title: "Dragons",
        Description: "about dragons",
        AuthorId: Guid.NewGuid(),
        Tags: ["dragons", "training"],
        CreatedAtUtc: new DateTime(2026, 1, 1, 0, 0, 0, DateTimeKind.Utc),
        UpdatedAtUtc: new DateTime(2026, 1, 2, 0, 0, 0, DateTimeKind.Utc));

    private static readonly ArticleSnapshot Snapshot = new(
        State.ArticleId,
        State.Revision,
        State.Slug,
        State.Title,
        State.Description,
        State.AuthorId,
        State.Tags,
        State.CreatedAtUtc,
        State.UpdatedAtUtc);

    [Fact]
    public void A_published_article_is_announced_with_its_snapshot()
    {
        var translated = ArticlesIntegrationEventTranslator.Translate(new ArticlePublishedDomainEvent(State));

        translated.ShouldHaveSingleItem().ShouldBe(new ArticlePublished(Snapshot));
    }

    [Fact]
    public void An_edited_article_is_announced_with_its_snapshot()
    {
        var translated = ArticlesIntegrationEventTranslator.Translate(new ArticleEditedDomainEvent(State));

        translated.ShouldHaveSingleItem().ShouldBe(new ArticleEdited(Snapshot));
    }

    [Fact]
    public void A_deleted_article_is_announced_with_its_id_and_revision()
    {
        var articleId = Guid.NewGuid();

        var translated = ArticlesIntegrationEventTranslator.Translate(new ArticleDeletedDomainEvent(articleId, 4));

        translated.ShouldHaveSingleItem().ShouldBe(new ArticleDeleted(articleId, 4));
    }

    [Fact]
    public void Any_other_domain_event_stays_inside_the_module()
    {
        var translated = ArticlesIntegrationEventTranslator.Translate(new SomethingInternalHappened());

        translated.ShouldBeEmpty();
    }

    private sealed record SomethingInternalHappened : DomainEvent;
}
