using System;
using System.Collections.Generic;
using System.Linq;
using System.Threading;
using System.Threading.Tasks;
using Conduit.Identity.Contracts.Queries;

namespace Conduit.Identity.Application.Queries.Profile;

internal sealed class ProfileQueryService(IUsersReadRepository usersReadRepository) : IProfileQueryService
{
    public async Task<IReadOnlyDictionary<Guid, ProfileDto>> GetProfilesAsync(
        IReadOnlyCollection<Guid> userIds,
        Guid? viewerId,
        CancellationToken ct = default
    )
    {
        var profiles = await usersReadRepository.GetProfilesAsync(userIds, viewerId, ct);
        return profiles.ToDictionary(
            p => p.Key,
            p => new ProfileDto(p.Value.Username, p.Value.Bio, p.Value.Image, p.Value.Following)
        );
    }

    public Task<IReadOnlyCollection<Guid>> GetFollowedUserIdsAsync(
        Guid followerId,
        CancellationToken ct = default
    ) => usersReadRepository.GetFollowedUserIdsAsync(followerId, ct);

    public Task<Guid?> FindUserIdAsync(
        string username,
        CancellationToken ct = default
    ) => usersReadRepository.FindUserIdAsync(username, ct);
}
