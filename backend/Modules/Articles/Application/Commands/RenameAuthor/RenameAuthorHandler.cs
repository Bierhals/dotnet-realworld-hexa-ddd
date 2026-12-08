using System.Threading;
using System.Threading.Tasks;
using Conduit.Articles.Domain.ValueObjects;
using Conduit.Shared.Application.Cqrs;
using ErrorOr;

namespace Conduit.Articles.Application.Commands.RenameAuthor;

/// <summary>
/// Idempotent: once applied, nothing carries the previous username any more, so a redelivered
/// command finds nothing to change. Identity guarantees that applying renames out of order is safe -
/// see <see cref="IAuthorRenaming"/>.
/// </summary>
public sealed class RenameAuthorHandler(IAuthorRenaming authorRenaming) : ICommandHandler<RenameAuthorCommand>
{
    public Task<ErrorOr<Success>> Handle(RenameAuthorCommand command, CancellationToken cancellationToken) =>
        Username.Create(command.PreviousUsername)
            .ThenAsync(previous => Username.Create(command.Username)
                .ThenDoAsync(current => authorRenaming.RenameAsync(previous, current, cancellationToken)))
            .Then(_ => Result.Success);
}
