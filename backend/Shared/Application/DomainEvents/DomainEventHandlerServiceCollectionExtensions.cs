using Conduit.Shared.Domain;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.DependencyInjection.Extensions;

namespace Conduit.Shared.Application.DomainEvents;

public static class DomainEventHandlerServiceCollectionExtensions
{
    /// <summary>
    /// Registers a handler and subscribes its event type, so that the unit of work puts events of
    /// that type into the outbox. The module's messaging still needs a Wolverine handler that hands
    /// the event to the registered handlers - MessagingArchitectureTests checks that it has one.
    /// </summary>
    public static IServiceCollection AddDomainEventHandler<TEvent, THandler>(this IServiceCollection services)
        where TEvent : IDomainEvent
        where THandler : class, IDomainEventHandler<TEvent>
    {
        services.AddDomainEventSubscriptions();
        services.AddScoped<IDomainEventHandler<TEvent>, THandler>();
        services.AddSingleton(new DomainEventSubscription(typeof(TEvent)));

        return services;
    }

    /// <summary>
    /// Registers the registry of subscribed domain event types and the dispatcher. Every module's
    /// unit of work depends on the registry, also when the module subscribes to none.
    /// </summary>
    public static IServiceCollection AddDomainEventSubscriptions(this IServiceCollection services)
    {
        services.TryAddSingleton<DomainEventSubscriptions>();
        services.TryAddScoped<DomainEventDispatcher>();

        return services;
    }
}
