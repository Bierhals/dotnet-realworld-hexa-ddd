using System.Threading;
using System.Threading.Tasks;
using Conduit.Articles.Domain.Events;
using Conduit.Shared.Infrastructure.Messaging;
using Wolverine.Attributes;

namespace Conduit.Articles.Infrastructure.Messaging;

/// <summary>
/// Receives the module's domain events from the local queue and passes them to the domain event
/// handlers of the Application layer. Keeps Wolverine out of that layer - see docs/domain-events.md.
/// </summary>
/// <remarks>
/// The handlers save through the unit of work, so Wolverine's own transaction is switched off.
/// If one handler fails, the message is retried and all handlers run again.
/// </remarks>
[NonTransactional]
public sealed class ArticleDomainEventsConsumer(DomainEventDispatcher dispatcher)
{
    public Task Handle(ArticleDeletedDomainEvent domainEvent, CancellationToken cancellationToken) =>
        dispatcher.DispatchAsync(domainEvent, cancellationToken);
}
