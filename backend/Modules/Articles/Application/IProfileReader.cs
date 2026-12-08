using System;
using System.Collections.Generic;
using System.Threading;
using System.Threading.Tasks;

namespace Conduit.Articles.Application;

/// <summary>
/// Author display data, which the Articles module does not own. The port and its DTO belong to
/// this module; the adapter that fetches the data from whoever owns accounts lives in
/// Conduit.Articles.Infrastructure. Users are referred to by id; the username is display data that
/// comes with the profile.
/// </summary>
public interface IProfileReader
{
    /// <summary>
    /// Batched on purpose - enriching a list of articles must not turn into one lookup per author.
    /// Ids without a profile are simply absent from the result.
    /// </summary>
    public Task<IReadOnlyDictionary<Guid, AuthorProfile>> GetAuthorProfilesAsync(
        IReadOnlyCollection<Guid> userIds,
        Guid? viewerId,
        CancellationToken cancellationToken = default);

    public Task<IReadOnlyCollection<Guid>> GetFollowedAuthorIdsAsync(
        Guid followerId,
        CancellationToken cancellationToken = default);

    /// <summary>
    /// Resolves a username as the REST API's filters address a user. <c>null</c> if no user has it.
    /// </summary>
    public Task<Guid?> FindUserIdAsync(
        string username,
        CancellationToken cancellationToken = default);
}

public sealed record AuthorProfile(string Username, string? Bio, string? Image, bool Following)
{
    /// <summary>
    /// Shown for an author id that no longer resolves to an account. It cannot clash with a real
    /// username: question marks are not allowed in one.
    /// </summary>
    public const string UnknownUsername = "???";

    public static AuthorProfile Unknown { get; } = new(UnknownUsername, null, null, false);
}
