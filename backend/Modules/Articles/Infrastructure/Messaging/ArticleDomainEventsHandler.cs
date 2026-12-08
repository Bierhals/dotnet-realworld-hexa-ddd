using System.Threading;
using System.Threading.Tasks;
using Conduit.Articles.Domain.Events;
using Conduit.Shared.Application.DomainEvents;
using Wolverine.Attributes;

namespace Conduit.Articles.Infrastructure.Messaging;

/// <summary>
/// Hands the domain events this module handles asynchronously to the reactions its Application
/// layer registered for them. A driving adapter like an endpoint: Wolverine stays out of the
/// Application layer. The unit of work only puts a domain event into the outbox when a reaction is
/// registered for it, and it is only ever delivered to a local queue - see docs/domain-events.md.
/// </summary>
/// <remarks>
/// The reactions commit through the module's unit of work, which owns the transaction, so Wolverine's
/// automatic transaction around this handler is switched off. If one reaction fails, the message is
/// retried as a whole and the reactions that already ran run again, which they have to tolerate.
/// </remarks>
[NonTransactional]
public sealed class ArticleDomainEventsHandler(DomainEventDispatcher dispatcher)
{
    public Task Handle(ArticleDeletedDomainEvent domainEvent, CancellationToken cancellationToken) =>
        dispatcher.DispatchAsync(domainEvent, cancellationToken);
}
