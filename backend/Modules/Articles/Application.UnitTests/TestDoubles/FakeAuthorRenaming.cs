using System.Collections.Generic;
using System.Threading;
using System.Threading.Tasks;
using Conduit.Articles.Domain.ValueObjects;

namespace Conduit.Articles.Application.UnitTests.TestDoubles;

internal sealed class FakeAuthorRenaming : IAuthorRenaming
{
    public List<(Username Previous, Username Current)> Renames { get; } = [];

    public Task RenameAsync(Username previousUsername, Username username, CancellationToken cancellationToken)
    {
        Renames.Add((previousUsername, username));
        return Task.CompletedTask;
    }
}
