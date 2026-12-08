using System;
using System.Threading;
using System.Threading.Tasks;
using Conduit.Shared.Application.DomainEvents;
using Conduit.Shared.Domain;
using Microsoft.Extensions.DependencyInjection;

namespace Conduit.Shared.Infrastructure.Messaging;

/// <summary>
/// Calls every <see cref="IDomainEventHandler{TEvent}"/> registered for a domain event, one after
/// the other.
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
