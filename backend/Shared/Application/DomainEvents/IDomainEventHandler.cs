using System.Threading;
using System.Threading.Tasks;
using Conduit.Shared.Domain;

namespace Conduit.Shared.Application.DomainEvents;

/// <summary>
/// Reacts to a domain event of its own module, after the change that raised it has been committed,
/// in a transaction of its own. Register it with
/// <see cref="DomainEventHandlerServiceCollectionExtensions.AddDomainEventHandler{TEvent, THandler}"/>.
/// See docs/domain-events.md.
/// </summary>
/// <remarks>
/// Delivery is at least once, so a handler must be idempotent. On failure, throw: the message is
/// retried and finally dead-lettered.
/// </remarks>
public interface IDomainEventHandler<in TEvent>
    where TEvent : IDomainEvent
{
    public Task Handle(TEvent domainEvent, CancellationToken cancellationToken);
}
