using Conduit.Shared.Application.DomainEvents;
using Microsoft.Extensions.DependencyInjection.Extensions;
using Wolverine;

namespace Conduit.Shared.Infrastructure.Messaging;

public static class DomainEventMessagingExtensions
{
    /// <summary>
    /// Sets up domain event handling for the whole host. Call it once, next to the modules'
    /// messaging. Every module's unit of work needs the registry, also without any handler.
    /// </summary>
    public static WolverineOptions AddDomainEventMessaging(this WolverineOptions options)
    {
        options.Services.TryAddSingleton<DomainEventHandlerRegistry>();
        options.Services.TryAddScoped<DomainEventDispatcher>();

        // The dispatcher looks up the handlers in the container at run time. Wolverine forbids that
        // in generated code by default, so it is allowed for this one type.
        options.CodeGeneration.AlwaysUseServiceLocationFor<DomainEventDispatcher>();

        return options;
    }
}
