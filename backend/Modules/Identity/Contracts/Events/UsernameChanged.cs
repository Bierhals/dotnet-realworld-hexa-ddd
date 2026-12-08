using Conduit.Shared.Contracts;

namespace Conduit.Identity.Contracts.Events;

/// <summary>
/// A user renamed themselves. Other modules that store the username update their copies.
/// </summary>
/// <remarks>
/// Carries the usernames only: nothing else about the user leaves the Identity module. Usernames
/// are no stable key, so Identity guarantees what a consumer needs to apply this safely without
/// ordering: a user can rename only once per lock period, and a given-up username cannot be taken
/// by anyone during that period. Applying the event is idempotent - once applied, no copy carries
/// the previous username any more.
/// </remarks>
public sealed record UsernameChanged(string PreviousUsername, string Username) : IIntegrationEvent;
