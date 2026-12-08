using System;
using System.Threading;
using System.Threading.Tasks;
using Conduit.Identity.Domain.ValueObjects;
using ErrorOr;

namespace Conduit.Identity.Domain.Services;

/// <summary>
/// Keeps track of the usernames given up by a rename and keeps them locked for a while - see
/// <see cref="ReleasedUsername"/>.
/// </summary>
public sealed class UsernameReleaseService(IReleasedUsernamesRepository releasedUsernames)
{
    public async Task<ErrorOr<Success>> EnsureCanBeTakenAsync(
        Username username, DateTime nowUtc, TimeSpan lockPeriod, CancellationToken ct = default)
    {
        var released = await releasedUsernames.FindAsync(username, ct);

        return released is null ? Result.Success : released.EnsureCanBeTaken(nowUtc, lockPeriod);
    }

    public async Task ReleaseAsync(Username username, DateTime nowUtc, CancellationToken ct = default)
    {
        var released = await releasedUsernames.FindAsync(username, ct);

        if (released is null)
        {
            await releasedUsernames.AddAsync(ReleasedUsername.Release(username, nowUtc), ct);
        }
        else
        {
            released.ReleaseAgain(nowUtc);
        }
    }
}
