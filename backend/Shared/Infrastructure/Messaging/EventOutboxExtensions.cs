using System;
using System.Collections.Generic;
using System.Linq;
using System.Threading;
using System.Threading.Tasks;
using Conduit.Shared.Application.DomainEvents;
using Conduit.Shared.Contracts;
using Conduit.Shared.Domain;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Logging;
using Wolverine.EntityFrameworkCore;

namespace Conduit.Shared.Infrastructure.Messaging;

/// <summary>
/// The one place where an aggregate's domain events meet messaging. Every module's unit of work
/// routes its save through here. Two kinds of events are handed to Wolverine's outbox: the
/// integration events a module translates its domain events into, for other modules, and the
/// domain events the module itself handles asynchronously. Every other domain event stays in
/// memory. See docs/domain-events.md.
/// </summary>
public static class EventOutboxExtensions
{
    // The LoggerMessage source generator requires a partial class, which a static extension class
    // can't be combined with here, so the delegate-based LoggerMessage.Define API is used instead.
    private static readonly Action<ILogger, string, Guid, DateTime, Exception?> LogDomainEvent =
        LoggerMessage.Define<string, Guid, DateTime>(
            LogLevel.Information,
            new EventId(0, "DomainEventRaised"),
            "Domain event {EventType} {EventId} occurred at {OccurredOnUtc}");

    // The payload may hold personal data such as an email address, so it is only written when
    // someone turns on Debug for diagnosis.
    private static readonly Action<ILogger, string, Guid, IDomainEvent, Exception?> LogDomainEventPayload =
        LoggerMessage.Define<string, Guid, IDomainEvent>(
            LogLevel.Debug,
            new EventId(1, "DomainEventPayload"),
            "Domain event {EventType} {EventId}: {DomainEvent}");

    /// <summary>
    /// Collects the domain events raised by the tracked aggregates, hands Wolverine the integration
    /// events translated from them and the domain events the module subscribed to, and commits all
    /// of them together with the change in a single transaction.
    /// </summary>
    /// <param name="translate">
    /// The module's translator: turns one domain event into the integration events other modules may
    /// react to, or none for a domain event that is of no interest outside the module.
    /// </param>
    /// <param name="subscriptions">
    /// The domain event types that have an <see cref="IDomainEventHandler{TEvent}"/>. Events of these
    /// types go into the outbox as they are and are delivered to a local queue only.
    /// </param>
    /// <remarks>
    /// Wolverine has to own the save: <c>SaveChangesAndFlushMessagesAsync</c> writes the entity
    /// changes and the outgoing message envelopes under one transaction and only then releases the
    /// messages for delivery. That is why this is a unit-of-work concern and not a
    /// <c>SaveChangesInterceptor</c> - an interceptor runs *inside* SaveChangesAsync and cannot
    /// wrap it.
    ///
    /// Delivery is at-least-once and unordered, so handlers must be idempotent.
    /// </remarks>
    public static async Task SaveChangesAndPublishEventsAsync<TDbContext>(
        this IDbContextOutbox<TDbContext> outbox,
        TDbContext context,
        Func<IDomainEvent, IEnumerable<IIntegrationEvent>> translate,
        DomainEventSubscriptions subscriptions,
        ILogger logger,
        CancellationToken cancellationToken)
        where TDbContext : DbContext
    {
        var aggregates = context.ChangeTracker
            .Entries<IAggregateRoot>()
            .Select(entry => entry.Entity)
            .Where(aggregate => aggregate.DomainEvents.Count > 0)
            .ToArray();

        foreach (var aggregate in aggregates)
        {
            foreach (var domainEvent in aggregate.DomainEvents)
            {
                var eventType = domainEvent.GetType().Name;
                LogDomainEvent(logger, eventType, domainEvent.Id, domainEvent.OccurredOnUtc, null);
                LogDomainEventPayload(logger, eventType, domainEvent.Id, domainEvent, null);

                if (subscriptions.HasHandler(domainEvent))
                {
                    await outbox.PublishAsync(domainEvent);
                }

                foreach (var integrationEvent in translate(domainEvent))
                {
                    await outbox.PublishAsync(integrationEvent);
                }
            }

            // Cleared before the save so that a second SaveChangesAsync on the same tracked
            // aggregate cannot publish the same event twice.
            aggregate.ClearDomainEvents();
        }

        await outbox.SaveChangesAndFlushMessagesAsync(cancellationToken);
    }
}
