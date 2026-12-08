using System.Threading;
using System.Threading.Tasks;
using Conduit.Articles.Domain.Events;
using Conduit.Shared.Application.DomainEvents;
using Wolverine.Attributes;

namespace Conduit.Articles.Infrastructure.Messaging;

/// <summary>
/// Receives the module's domain events from the local queue and passes them to the reactions of the
/// Application layer. Keeps Wolverine out of that layer - see docs/domain-events.md.
/// </summary>
/// <remarks>
/// The reactions save through the unit of work, so Wolverine's own transaction is switched off.
/// If one reaction fails, the message is retried and all reactions run again.
/// </remarks>
[NonTransactional]
public sealed class ArticleDomainEventsHandler(DomainEventDispatcher dispatcher)
{
    public Task Handle(ArticleDeletedDomainEvent domainEvent, CancellationToken cancellationToken) =>
        dispatcher.DispatchAsync(domainEvent, cancellationToken);
}
