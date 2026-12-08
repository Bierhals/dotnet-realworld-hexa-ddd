using System;
using System.Collections.Generic;
using System.Linq;
using System.Threading;
using System.Threading.Tasks;

namespace Conduit.Articles.Application;

/// <summary>
/// Turns projections into read models by resolving their authors in a single batched lookup.
/// <see cref="IProfileReader"/> answers for every id, orphaned authors included.
/// </summary>
internal static class AuthorProfileResolver
{
    public static async Task<IReadOnlyCollection<ArticleReadModel>> ToReadModelsAsync(
        IReadOnlyCollection<ArticleProjection> articles,
        IProfileReader profileReader,
        Guid? viewerId,
        CancellationToken cancellationToken)
    {
        var profiles = await GetProfilesAsync(
            [.. articles.Select(article => article.AuthorId).Distinct()],
            profileReader,
            viewerId,
            cancellationToken);

        return [.. articles.Select(article => new ArticleReadModel(
            article.Slug,
            article.Title,
            article.Description,
            article.Body,
            article.TagList,
            article.CreatedAt,
            article.UpdatedAt,
            article.Favorited,
            article.FavoritesCount,
            profiles[article.AuthorId]))];
    }

    public static async Task<IReadOnlyCollection<CommentReadModel>> ToReadModelsAsync(
        IReadOnlyCollection<CommentProjection> comments,
        IProfileReader profileReader,
        Guid? viewerId,
        CancellationToken cancellationToken)
    {
        var profiles = await GetProfilesAsync(
            [.. comments.Select(comment => comment.AuthorId).Distinct()],
            profileReader,
            viewerId,
            cancellationToken);

        return [.. comments.Select(comment => new CommentReadModel(
            comment.Id,
            comment.Body,
            comment.CreatedAt,
            comment.UpdatedAt,
            profiles[comment.AuthorId]))];
    }

    private static async Task<IReadOnlyDictionary<Guid, AuthorProfile>> GetProfilesAsync(
        IReadOnlyCollection<Guid> userIds,
        IProfileReader profileReader,
        Guid? viewerId,
        CancellationToken cancellationToken) =>
        userIds.Count == 0
            ? new Dictionary<Guid, AuthorProfile>()
            : await profileReader.GetAuthorProfilesAsync(userIds, viewerId, cancellationToken);
}
