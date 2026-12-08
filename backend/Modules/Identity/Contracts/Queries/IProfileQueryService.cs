using System;
using System.Collections.Generic;
using System.Threading;
using System.Threading.Tasks;

namespace Conduit.Identity.Contracts.Queries;

/// <summary>
/// What other modules may read about users. They refer to users by their id, which never changes;
/// the username is display data and can be renamed at any time.
/// </summary>
public interface IProfileQueryService
{
    /// <summary>
    /// Ids without a user are absent from the result.
    /// </summary>
    public Task<IReadOnlyDictionary<Guid, ProfileDto>> GetProfilesAsync(
        IReadOnlyCollection<Guid> userIds,
        Guid? viewerId,
        CancellationToken ct = default
    );

    public Task<IReadOnlyCollection<Guid>> GetFollowedUserIdsAsync(
        Guid followerId,
        CancellationToken ct = default
    );

    /// <summary>
    /// Resolves a username as the outside world addresses a user, e.g. in a filter of the REST API.
    /// </summary>
    public Task<Guid?> FindUserIdAsync(
        string username,
        CancellationToken ct = default
    );
}

public sealed record ProfileDto(string Username, string? Bio, string? Image, bool Following);
