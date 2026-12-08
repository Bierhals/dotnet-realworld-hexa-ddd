using System;
using Conduit.Shared.Application.Cqrs;

namespace Conduit.Identity.Application.Commands.AuthenticateUser;

/// <summary>
/// Returns the id of the authenticated user.
/// </summary>
public sealed record AuthenticateUserCommand() : ICommand<Guid>
{
    public required string Email { get; init; }

    public required string Password { get; init; }
}
