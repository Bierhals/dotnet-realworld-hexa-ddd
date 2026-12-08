namespace Conduit.Shared.Contracts;

/// <summary>
/// Marks a message that a module publishes for other modules to react to. Only integration events
/// cross module boundaries: the translation from domain events is typed against this interface, so
/// a domain event handed to it by mistake does not compile. See docs/domain-events.md.
/// </summary>
public interface IIntegrationEvent;
