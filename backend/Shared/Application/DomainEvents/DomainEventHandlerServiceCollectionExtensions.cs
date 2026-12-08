using Conduit.Shared.Domain;
using Microsoft.Extensions.DependencyInjection;

namespace Conduit.Shared.Application.DomainEvents;

public static class DomainEventHandlerServiceCollectionExtensions
{
    /// <summary>
    /// Registers a domain event handler. From then on, the unit of work puts events of this type into
    /// the outbox. The module also needs a consumer method for the event type in its messaging.
    /// </summary>
    public static IServiceCollection AddDomainEventHandler<TEvent, THandler>(this IServiceCollection services)
        where TEvent : IDomainEvent
        where THandler : class, IDomainEventHandler<TEvent>
    {
        services.AddScoped<IDomainEventHandler<TEvent>, THandler>();
        services.AddSingleton(new DomainEventHandlerRegistration(typeof(TEvent)));

        return services;
    }
}
