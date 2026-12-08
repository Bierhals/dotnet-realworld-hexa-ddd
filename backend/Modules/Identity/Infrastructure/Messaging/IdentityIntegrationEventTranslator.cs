using System.Collections.Generic;
using Conduit.Identity.Contracts.Events;
using Conduit.Identity.Domain.Events;
using Conduit.Shared.Contracts;
using Conduit.Shared.Domain;

namespace Conduit.Identity.Infrastructure.Messaging;

/// <summary>
/// Decides which of the module's domain events other modules get to hear about, and in which form.
/// Only usernames leave the module: ids, email addresses and the rest of the profile stay internal.
/// Runs in the unit of work while it saves, so the integration events go into the outbox in the
/// same transaction as the change - see docs/domain-events.md.
/// </summary>
public static class IdentityIntegrationEventTranslator
{
    public static IEnumerable<IIntegrationEvent> Translate(IDomainEvent domainEvent) =>
        domainEvent switch
        {
            UsernameChangedDomainEvent changed => [new UsernameChanged(changed.PreviousUsername, changed.Username)],
            _ => [],
        };
}
