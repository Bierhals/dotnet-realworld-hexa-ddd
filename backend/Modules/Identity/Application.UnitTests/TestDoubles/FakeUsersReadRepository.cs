using System;
using System.Collections.Generic;
using System.Linq;
using System.Threading;
using System.Threading.Tasks;
using Conduit.Identity.Application.Queries.CurrentUser;
using Conduit.Identity.Application.Queries.Profile;
using Conduit.Shared.Domain;

namespace Conduit.Identity.Application.UnitTests.TestDoubles;

internal sealed class FakeUsersReadRepository : IUsersReadRepository
{
    private readonly Dictionary<Guid, User> _users = [];
    private readonly HashSet<(Guid Follower, Guid Followed)> _follows = [];

    public Guid AddUser(User user)
    {
        var id = Guid.NewGuid();
        _users.Add(id, user);
        return id;
    }

    public Guid IdOf(string username) => _users.Single(u => u.Value.Username == username).Key;

    public void AddFollow(string followerUsername, string followedUsername) =>
        _follows.Add((IdOf(followerUsername), IdOf(followedUsername)));

    public Task<Result<User>> GetByIdAsync(Guid userId, CancellationToken ct = default) =>
        Task.FromResult<Result<User>>(_users.TryGetValue(userId, out var user) ? user : Error.NotFound("User.NotFound", "No user was found."));

    public Task<Result<Profile>> GetProfileAsync(string username, Guid? viewerId, CancellationToken ct = default)
    {
        var entry = _users.SingleOrDefault(u => u.Value.Username == username);
        if (entry.Value is null)
        {
            return Task.FromResult<Result<Profile>>(Error.NotFound("User.NotFound", "No user was found."));
        }

        return Task.FromResult<Result<Profile>>(ToProfile(entry.Key, entry.Value, viewerId));
    }

    public Task<IReadOnlyDictionary<Guid, Profile>> GetProfilesAsync(IReadOnlyCollection<Guid> userIds, Guid? viewerId, CancellationToken ct = default)
    {
        IReadOnlyDictionary<Guid, Profile> profiles = _users
            .Where(u => userIds.Contains(u.Key))
            .ToDictionary(u => u.Key, u => ToProfile(u.Key, u.Value, viewerId));
        return Task.FromResult(profiles);
    }

    public Task<IReadOnlyCollection<Guid>> GetFollowedUserIdsAsync(Guid followerId, CancellationToken ct = default)
    {
        IReadOnlyCollection<Guid> followed = [.. _follows.Where(f => f.Follower == followerId).Select(f => f.Followed)];
        return Task.FromResult(followed);
    }

    public Task<Guid?> FindUserIdAsync(string username, CancellationToken ct = default) =>
        Task.FromResult(_users.Where(u => u.Value.Username == username).Select(u => (Guid?)u.Key).SingleOrDefault());

    private Profile ToProfile(Guid userId, User user, Guid? viewerId) => new()
    {
        Username = user.Username,
        Bio = user.Bio,
        Image = user.Image,
        Following = viewerId is { } viewer && _follows.Contains((viewer, userId)),
    };
}
