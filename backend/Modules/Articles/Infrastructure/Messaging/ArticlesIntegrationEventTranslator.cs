using System.Collections.Generic;
using Conduit.Articles.Contracts.Events;
using Conduit.Articles.Domain.Events;
using Conduit.Shared.Contracts;
using Conduit.Shared.Domain;

namespace Conduit.Articles.Infrastructure.Messaging;

/// <summary>
/// Decides which of the module's domain events other modules get to hear about, and in which form,
/// so that nothing outside Articles ever sees a domain type. Runs in the unit of work while it
/// saves: the integration events go into the outbox in the same transaction as the change. Domain
/// events the module reacts to itself do not pass through here - see docs/domain-events.md.
/// </summary>
public static class ArticlesIntegrationEventTranslator
{
    public static IEnumerable<IIntegrationEvent> Translate(IDomainEvent domainEvent) =>
        domainEvent switch
        {
            ArticlePublishedDomainEvent published => [new ArticlePublished(ToSnapshot(published.Article))],
            ArticleEditedDomainEvent edited => [new ArticleEdited(ToSnapshot(edited.Article))],
            ArticleDeletedDomainEvent deleted => [new ArticleDeleted(deleted.ArticleId, deleted.Revision)],
            _ => [],
        };

    private static ArticleSnapshot ToSnapshot(ArticleState state) =>
        new(
            state.ArticleId,
            state.Revision,
            state.Slug,
            state.Title,
            state.Description,
            state.AuthorId,
            state.Tags,
            state.CreatedAtUtc,
            state.UpdatedAtUtc);
}
