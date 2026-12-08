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

        // Authors come from authenticated users and accounts are never deleted, so an id without
        // an account means the data is inconsistent. The content stays readable regardless.
        foreach (var orphanedId in userIds.Where(userId => !profiles.ContainsKey(userId)))
        {
            LogOrphanedAuthor(logger, orphanedId);
        }

        return profiles.ToDictionary(
            profile => profile.Key,
            profile => new AuthorProfile(
                profile.Value.Username,
                profile.Value.Bio,
                profile.Value.Image,
                profile.Value.Following));
    }

    public Task<IReadOnlyCollection<Guid>> GetFollowedAuthorIdsAsync(
        Guid followerId,
        CancellationToken cancellationToken = default) =>
        profileQueryService.GetFollowedUserIdsAsync(followerId, cancellationToken);

    public Task<Guid?> FindUserIdAsync(
        string username,
        CancellationToken cancellationToken = default) =>
        profileQueryService.FindUserIdAsync(username, cancellationToken);

    [LoggerMessage(Level = LogLevel.Warning, Message = "Author {UserId} has no account in the Identity module")]
    private static partial void LogOrphanedAuthor(ILogger logger, Guid userId);
}
