using System;

namespace Conduit.Shared.Domain;

public abstract record DomainEvent : IDomainEvent
{
    // init, so that a domain event read back from the outbox keeps its id and time.
    public Guid Id { get; init; } = Guid.NewGuid();
    public DateTime OccurredOnUtc { get; init; } = DateTime.UtcNow;
}
