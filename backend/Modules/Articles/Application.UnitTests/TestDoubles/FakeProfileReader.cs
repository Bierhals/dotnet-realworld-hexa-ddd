using System;
using System.Collections.Generic;
using System.Linq;
using System.Threading;
using System.Threading.Tasks;
using Conduit.Articles.Application;

namespace Conduit.Articles.Application.UnitTests.TestDoubles;

/// <summary>
/// Stands in for the Identity module: only seeded users have an account.
/// </summary>
internal sealed class FakeProfileReader : IProfileReader
{
    private readonly Dictionary<Guid, AuthorProfile> _profiles = [];
    private readonly Dictionary<Guid, List<Guid>> _following = [];

    public void Seed(string username, string? bio = null, string? image = null) =>
        _profiles[TestUsers.Id(username)] = new AuthorProfile(username, bio, image, false);

    public void Follows(string follower, params string[] followed) =>
        _following[TestUsers.Id(follower)] = [.. followed.Select(TestUsers.Id)];

    public Task<IReadOnlyDictionary<Guid, AuthorProfile>> GetAuthorProfilesAsync(
        IReadOnlyCollection<Guid> userIds,
        Guid? viewerId,
        CancellationToken cancellationToken = default)
    {
        var followedByViewer = viewerId is { } viewer && _following.TryGetValue(viewer, out var followed)
            ? followed
            : [];

        IReadOnlyDictionary<Guid, AuthorProfile> result = userIds
            .Where(_profiles.ContainsKey)
            .ToDictionary(
                userId => userId,
                userId => _profiles[userId] with { Following = followedByViewer.Contains(userId) });

        return Task.FromResult(result);
    }

    public Task<IReadOnlyCollection<Guid>> GetFollowedAuthorIdsAsync(
        Guid followerId,
        CancellationToken cancellationToken = default)
    {
        IReadOnlyCollection<Guid> followed = _following.TryGetValue(followerId, out var ids) ? ids : [];

        return Task.FromResult(followed);
    }

    public Task<Guid?> FindUserIdAsync(string username, CancellationToken cancellationToken = default) =>
        Task.FromResult(_profiles.Where(profile => profile.Value.Username == username).Select(profile => (Guid?)profile.Key).SingleOrDefault());
}
