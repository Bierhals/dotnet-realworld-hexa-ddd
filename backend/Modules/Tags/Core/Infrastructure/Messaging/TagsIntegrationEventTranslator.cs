using System.Collections.Generic;
using Conduit.Shared.Contracts;
using Conduit.Shared.Domain;

namespace Conduit.Tags.Core.Infrastructure.Messaging;

/// <summary>
/// Decides which of the module's domain events other modules get to hear about. Tags publishes no
/// integration events yet, so all of them stay inside the module. The first integration event only
/// takes a case here - see docs/domain-events.md.
/// </summary>
public static class TagsIntegrationEventTranslator
{
    public static IEnumerable<IIntegrationEvent> Translate(IDomainEvent domainEvent) => [];
}
