using System;
using System.Collections.Generic;
using System.Linq;
using Conduit.Shared.Domain;

namespace Conduit.Shared.Application.DomainEvents;

/// <summary>
/// One domain event type that has at least one <see cref="IDomainEventHandler{TEvent}"/>.
/// </summary>
public sealed record DomainEventHandlerRegistration(Type EventType);

/// <summary>
/// The domain event types with a registered handler. Only these go into the outbox; all other domain
/// events stay in memory.
/// </summary>
/// <remarks>
/// One instance for the whole host, not one per module. Every unit of work sees the event types of
/// all modules, which is harmless: it only ever asks about events its own aggregates raised.
/// </remarks>
public sealed class DomainEventHandlerRegistry(IEnumerable<DomainEventHandlerRegistration> registrations)
{
    private readonly HashSet<Type> _eventTypes = [.. registrations.Select(registration => registration.EventType)];

    public IReadOnlyCollection<Type> EventTypes => _eventTypes;

    public bool HasHandler(IDomainEvent domainEvent) => _eventTypes.Contains(domainEvent.GetType());
}
