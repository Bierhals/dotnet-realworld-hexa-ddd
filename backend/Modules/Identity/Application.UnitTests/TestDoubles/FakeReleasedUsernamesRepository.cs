using System.Collections.Generic;
using System.Linq;
using System.Threading;
using System.Threading.Tasks;
using Conduit.Identity.Domain;
using Conduit.Identity.Domain.ValueObjects;

namespace Conduit.Identity.Application.UnitTests.TestDoubles;

internal sealed class FakeReleasedUsernamesRepository : IReleasedUsernamesRepository
{
    private readonly List<ReleasedUsername> _releasedUsernames = [];

    public IReadOnlyList<ReleasedUsername> ReleasedUsernames => _releasedUsernames;

    public Task<ReleasedUsername?> FindAsync(Username username, CancellationToken ct = default) =>
        Task.FromResult(_releasedUsernames.SingleOrDefault(r => r.Id == username));

    public Task AddAsync(ReleasedUsername releasedUsername, CancellationToken ct = default)
    {
        _releasedUsernames.Add(releasedUsername);
        return Task.CompletedTask;
    }
}
