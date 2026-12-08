using System.Threading;
using System.Threading.Tasks;
using Conduit.Identity.Domain;
using Conduit.Identity.Domain.ValueObjects;

namespace Conduit.Identity.Infrastructure.Persistence;

public sealed class ReleasedUsernamesRepository(IdentityDbContext dbContext) : IReleasedUsernamesRepository
{
    public async Task<ReleasedUsername?> FindAsync(Username username, CancellationToken ct = default) =>
        await dbContext.ReleasedUsernames.FindAsync([username], ct);

    public async Task AddAsync(ReleasedUsername releasedUsername, CancellationToken ct = default) =>
        await dbContext.ReleasedUsernames.AddAsync(releasedUsername, ct);
}
