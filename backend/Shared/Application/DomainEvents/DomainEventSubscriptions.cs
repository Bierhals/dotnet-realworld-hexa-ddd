using System;
using System.Collections.Generic;
using System.Linq;
using Conduit.Shared.Domain;

namespace Conduit.Shared.Application.DomainEvents;

/// <summary>
/// One domain event type that has at least one <see cref="IDomainEventHandler{TEvent}"/>.
/// </summary>
public sealed record DomainEventSubscription(Type EventType);

/// <summary>
/// The domain event types that are handled asynchronously within their module. The unit of work
/// asks this before it saves: only these events go into the outbox, every other one stays in memory.
/// </summary>
public sealed class DomainEventSubscriptions(IEnumerable<DomainEventSubscription> subscriptions)
{
    private readonly HashSet<Type> _eventTypes = [.. subscriptions.Select(subscription => subscription.EventType)];

    public IReadOnlyCollection<Type> EventTypes => _eventTypes;

    public bool HasHandler(IDomainEvent domainEvent) => _eventTypes.Contains(domainEvent.GetType());
}
