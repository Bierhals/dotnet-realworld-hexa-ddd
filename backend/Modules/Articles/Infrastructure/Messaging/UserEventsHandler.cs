using System;
using System.Threading;
using System.Threading.Tasks;
using Conduit.Articles.Application.Commands.RenameAuthor;
using Conduit.Identity.Contracts.Events;
using Conduit.Shared.Application.Cqrs;
using Wolverine.Attributes;

namespace Conduit.Articles.Infrastructure.Messaging;

/// <summary>
/// Keeps the usernames this module stores in step with the accounts in the Identity module. A
/// driving adapter like an endpoint: it translates Identity's integration events into calls against
/// this module's own application layer.
/// </summary>
/// <remarks>
/// The rename commits its own transaction, so Wolverine's automatic transaction around this handler
/// is switched off - it would fight over the connection. Delivery is therefore at-least-once, which
/// is harmless: once applied, a rename finds nothing left to change.
/// </remarks>
[NonTransactional]
public sealed class UserEventsHandler(ICommandHandler<RenameAuthorCommand> renameAuthor)
{
    public async Task Handle(UsernameChanged message, CancellationToken cancellationToken)
    {
        var result = await renameAuthor.Handle(
            new RenameAuthorCommand { PreviousUsername = message.PreviousUsername, Username = message.Username },
            cancellationToken);

        // Identity validated both names already, so a failure here is not something the sender can
        // fix: throwing hands the message to Wolverine's retry and dead-letter handling.
        if (result.IsError)
        {
            throw new InvalidOperationException(
                $"The articles module rejected a username change: {result.FirstError.Description}");
        }
    }
}
