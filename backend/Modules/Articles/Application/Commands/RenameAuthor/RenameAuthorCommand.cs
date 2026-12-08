using Conduit.Shared.Application.Cqrs;

namespace Conduit.Articles.Application.Commands.RenameAuthor;

/// <summary>
/// An account was renamed in the Identity module: everything this module stores under the previous
/// username moves to the new one.
/// </summary>
public sealed record RenameAuthorCommand : ICommand
{
    public required string PreviousUsername { get; init; }
    public required string Username { get; init; }
}
