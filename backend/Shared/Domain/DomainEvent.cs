using System;

namespace Conduit.Shared.Domain;

public abstract record DomainEvent : IDomainEvent
{
    // Settable on init so that a domain event handled asynchronously within its module keeps its
    // identity and time when it is read back from the outbox.
    public Guid Id { get; init; } = Guid.NewGuid();
    public DateTime OccurredOnUtc { get; init; } = DateTime.UtcNow;
}
