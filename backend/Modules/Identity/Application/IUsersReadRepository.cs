using System;
using System.Collections.Generic;
using System.Threading;
using System.Threading.Tasks;
using Conduit.Identity.Application.Queries.CurrentUser;
using Conduit.Identity.Application.Queries.Profile;
using Conduit.Shared.Domain;

namespace Conduit.Identity.Application;

public interface IUsersReadRepository
{
    public Task<Result<User>> GetByIdAsync(Guid userId, CancellationToken ct = default);

    public Task<Result<Profile>> GetProfileAsync(string username, Guid? viewerId, CancellationToken ct = default);

    public Task<IReadOnlyDictionary<Guid, Profile>> GetProfilesAsync(IReadOnlyCollection<Guid> userIds, Guid? viewerId, CancellationToken ct = default);

    public Task<IReadOnlyCollection<Guid>> GetFollowedUserIdsAsync(Guid followerId, CancellationToken ct = default);

    public Task<Guid?> FindUserIdAsync(string username, CancellationToken ct = default);
}
