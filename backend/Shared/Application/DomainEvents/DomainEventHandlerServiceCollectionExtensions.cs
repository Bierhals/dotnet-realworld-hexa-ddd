using Conduit.Shared.Domain;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.DependencyInjection.Extensions;

namespace Conduit.Shared.Application.DomainEvents;

public static class DomainEventHandlerServiceCollectionExtensions
{
    /// <summary>
    /// Registers a reaction. From then on, the unit of work puts events of this type into the
    /// outbox. The module also needs an adapter method for the event type in its messaging.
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
    /// Registers <see cref="DomainEventSubscriptions"/> and the dispatcher. Every module's unit of
    /// work needs them, also without any reaction.
    /// </summary>
    public static IServiceCollection AddDomainEventSubscriptions(this IServiceCollection services)
    {
        services.TryAddSingleton<DomainEventSubscriptions>();
        services.TryAddScoped<DomainEventDispatcher>();

        return services;
    }
}
