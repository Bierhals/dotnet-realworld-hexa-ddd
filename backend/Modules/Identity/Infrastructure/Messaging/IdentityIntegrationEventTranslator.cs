using System.Collections.Generic;
using Conduit.Shared.Contracts;
using Conduit.Shared.Domain;

namespace Conduit.Identity.Infrastructure.Messaging;

/// <summary>
/// Decides which of the module's domain events other modules get to hear about. Identity publishes no
/// integration events yet, so all of them stay inside the module. The first integration event only
/// takes a case here - see docs/domain-events.md.
/// </summary>
public static class IdentityIntegrationEventTranslator
{
    public static IEnumerable<IIntegrationEvent> Translate(IDomainEvent domainEvent) => [];
}
