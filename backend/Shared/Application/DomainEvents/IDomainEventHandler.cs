using System.Threading;
using System.Threading.Tasks;
using Conduit.Shared.Domain;

namespace Conduit.Shared.Application.DomainEvents;

/// <summary>
/// Reacts to a domain event of the module it belongs to, asynchronously and in a transaction of its
/// own, after the change that raised the event has been committed. Registering a handler with
/// <see cref="DomainEventHandlerServiceCollectionExtensions.AddDomainEventHandler{TEvent, THandler}"/>
/// is what makes the unit of work put the event into the outbox. See docs/domain-events.md.
/// </summary>
/// <remarks>
/// Delivery is at least once, so a handler must be idempotent. A failure is not something the
/// sender can fix: throw, and the message is retried and finally dead-lettered.
/// </remarks>
public interface IDomainEventHandler<in TEvent>
    where TEvent : IDomainEvent
{
    public Task Handle(TEvent domainEvent, CancellationToken cancellationToken);
}
