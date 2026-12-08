using System;
using Conduit.Shared.Application.Cqrs;

namespace Conduit.Identity.Application.Commands.RegisterUser;

/// <summary>
/// Returns the id of the new user, which identifies them from then on.
/// </summary>
public sealed record RegisterUserCommand() : ICommand<Guid>
{
    public required string Username { get; init; }
    public required string Email { get; init; }
    public required string Password { get; init; }
}
