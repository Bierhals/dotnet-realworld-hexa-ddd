using System.Threading;
using System.Threading.Tasks;
using Conduit.Identity.Domain.ValueObjects;

namespace Conduit.Identity.Domain;

public interface IReleasedUsernamesRepository
{
    public Task<ReleasedUsername?> FindAsync(Username username, CancellationToken ct = default);
    public Task AddAsync(ReleasedUsername releasedUsername, CancellationToken ct = default);
}
