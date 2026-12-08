using System;
using System.Collections.Generic;
using System.Linq;
using System.Threading;
using System.Threading.Tasks;
using Conduit.Articles.Application;
using Conduit.Identity.Contracts.Queries;
using Microsoft.Extensions.Logging;

namespace Conduit.Articles.Infrastructure.Adapters;

/// <summary>
/// Adapts the Identity module's public query contract to the port the Articles module owns. This
/// is the only place in Articles that is allowed to know Identity exists.
/// </summary>
internal sealed partial class IdentityProfileReaderAdapter(
    IProfileQueryService profileQueryService,
    ILogger<IdentityProfileReaderAdapter> logger) : IProfileReader
{
    public async Task<IReadOnlyDictionary<Guid, AuthorProfile>> GetAuthorProfilesAsync(
        IReadOnlyCollection<Guid> userIds,
        Guid? viewerId,
        CancellationToken cancellationToken = default)
    {
        var profiles = await profileQueryService.GetProfilesAsync(userIds, viewerId, cancellationToken);

        return userIds.Distinct().ToDictionary(userId => userId, userId => ToAuthorProfile(userId, profiles));
    }

    private AuthorProfile ToAuthorProfile(Guid userId, IReadOnlyDictionary<Guid, ProfileDto> profiles)
    {
        if (!profiles.TryGetValue(userId, out var profile))
        {
            // Authors come from authenticated users and accounts are never deleted, so an id
            // without an account means the data is inconsistent. The content stays readable
            // regardless. Debug only: the same orphan is hit on every read that shows it.
            LogOrphanedAuthor(logger, userId);
            profile = ProfileDto.Unknown;
        }

        return new AuthorProfile(profile.Username, profile.Bio, profile.Image, profile.Following);
    }

    public Task<IReadOnlyCollection<Guid>> GetFollowedAuthorIdsAsync(
        Guid followerId,
        CancellationToken cancellationToken = default) =>
        profileQueryService.GetFollowedUserIdsAsync(followerId, cancellationToken);

    public Task<Guid?> FindUserIdAsync(
        string username,
        CancellationToken cancellationToken = default) =>
        profileQueryService.FindUserIdAsync(username, cancellationToken);

    [LoggerMessage(Level = LogLevel.Debug, Message = "Author {UserId} has no account in the Identity module")]
    private static partial void LogOrphanedAuthor(ILogger logger, Guid userId);
}
