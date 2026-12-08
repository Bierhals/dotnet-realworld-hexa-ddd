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
/// The domain event types with a registered reaction. Only these go into the outbox; all other
/// domain events stay in memory.
/// </summary>
public sealed class DomainEventSubscriptions(IEnumerable<DomainEventSubscription> subscriptions)
{
    private readonly HashSet<Type> _eventTypes = [.. subscriptions.Select(subscription => subscription.EventType)];

    public IReadOnlyCollection<Type> EventTypes => _eventTypes;

    public bool HasHandler(IDomainEvent domainEvent) => _eventTypes.Contains(domainEvent.GetType());
}
