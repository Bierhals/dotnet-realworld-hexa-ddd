using System;
using System.Threading;
using System.Threading.Tasks;
using Conduit.Shared.Domain;
using Microsoft.Extensions.DependencyInjection;

namespace Conduit.Shared.Application.DomainEvents;

/// <summary>
/// Hands a domain event to every <see cref="IDomainEventHandler{TEvent}"/> registered for it, one
/// after the other. A module's messaging adapter calls this for each domain event it receives.
/// </summary>
public sealed class DomainEventDispatcher(IServiceProvider serviceProvider)
{
    public async Task DispatchAsync<TEvent>(TEvent domainEvent, CancellationToken cancellationToken)
        where TEvent : IDomainEvent
    {
        foreach (var handler in serviceProvider.GetServices<IDomainEventHandler<TEvent>>())
        {
            await handler.Handle(domainEvent, cancellationToken);
        }
    }
}
