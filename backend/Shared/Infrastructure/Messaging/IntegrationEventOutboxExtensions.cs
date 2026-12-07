using System;
using System.Collections.Generic;
using System.Linq;
using System.Threading;
using System.Threading.Tasks;
using Conduit.Shared.Domain;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Logging;
using Wolverine.EntityFrameworkCore;

namespace Conduit.Shared.Infrastructure.Messaging;

/// <summary>
/// The one place where an aggregate's domain events meet messaging. Every module's unit of work
/// routes its save through here. Domain events stay in memory: only the integration events a module
/// translates them into are handed to Wolverine's outbox. See docs/domain-events.md.
/// </summary>
public static class IntegrationEventOutboxExtensions
{
    // The LoggerMessage source generator requires a partial class, which a static extension class
    // can't be combined with here, so the delegate-based LoggerMessage.Define API is used instead.
    private static readonly Action<ILogger, string, DateTime, object, Exception?> LogDomainEvent =
        LoggerMessage.Define<string, DateTime, object>(
            LogLevel.Information,
            new EventId(0, "DomainEventRaised"),
            "Domain event {EventType} occurred at {OccurredOnUtc}: {DomainEvent}");

    private static readonly IEnumerable<object> NoIntegrationEvents = [];

    /// <summary>
    /// Collects the domain events raised by the tracked aggregates, translates them into
    /// integration events, hands those to Wolverine, and commits them together with the change in a
    /// single transaction.
    /// </summary>
    /// <param name="translate">
    /// Turns one domain event into the integration events other modules may react to - none for a
    /// domain event that is of no interest outside the module. Domain events themselves are never
    /// persisted.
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
    public static async Task SaveChangesAndPublishIntegrationEventsAsync<TDbContext>(
        this IDbContextOutbox<TDbContext> outbox,
        TDbContext context,
        Func<IDomainEvent, IEnumerable<object>> translate,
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
                LogDomainEvent(logger, domainEvent.GetType().Name, domainEvent.OccurredOnUtc, domainEvent, null);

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

    /// <summary>
    /// The same save for a module that publishes no integration events yet: its domain events are
    /// logged and dropped. The save still goes through the outbox, so that adding the first
    /// integration event only takes a translation.
    /// </summary>
    public static Task SaveChangesAndPublishIntegrationEventsAsync<TDbContext>(
        this IDbContextOutbox<TDbContext> outbox,
        TDbContext context,
        ILogger logger,
        CancellationToken cancellationToken)
        where TDbContext : DbContext =>
        outbox.SaveChangesAndPublishIntegrationEventsAsync(
            context, _ => NoIntegrationEvents, logger, cancellationToken);
}
