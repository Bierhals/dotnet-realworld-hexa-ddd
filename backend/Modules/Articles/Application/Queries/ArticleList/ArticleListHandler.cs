using System;
using System.Threading;
using System.Threading.Tasks;
using Conduit.Shared.Application;
using Conduit.Shared.Application.Cqrs;
using ErrorOr;

namespace Conduit.Articles.Application.Queries.ArticleList;

public sealed class ArticleListHandler(
    IArticlesReadRepository articlesReadRepository,
    IProfileReader profileReader,
    ICurrentUserAccessor currentUserAccessor) : IQueryHandler<ArticleListQuery, ArticleListReadModel>
{
    private static readonly ArticleListReadModel Empty = new([], 0);

    public async Task<ErrorOr<ArticleListReadModel>> Handle(ArticleListQuery query, CancellationToken cancellationToken)
    {
        var viewerId = currentUserAccessor.GetCurrentUserId();

        // The API filters by username, but articles refer to their author by id. A username that
        // belongs to no one cannot match any article.
        var authorId = await FindUserIdAsync(query.Author, cancellationToken);
        var favoritedById = await FindUserIdAsync(query.FavoritedBy, cancellationToken);
        if (authorId is { Found: false } || favoritedById is { Found: false })
        {
            return Empty;
        }

        var filter = new ArticleListFilter
        {
            Tag = query.Tag,
            AuthorId = authorId?.Id,
            FavoritedById = favoritedById?.Id,
            Limit = query.Limit,
            Offset = query.Offset,
        };

        var page = await articlesReadRepository.ListAsync(filter, viewerId, cancellationToken);

        var articles = await AuthorProfileResolver.ToReadModelsAsync(
            page.Articles,
            profileReader,
            viewerId,
            cancellationToken);

        return new ArticleListReadModel(articles, page.TotalCount);
    }

    /// <summary>
    /// <c>null</c> when the filter was not given at all.
    /// </summary>
    private async Task<(bool Found, Guid? Id)?> FindUserIdAsync(string? username, CancellationToken cancellationToken)
    {
        if (string.IsNullOrWhiteSpace(username))
        {
            return null;
        }

        var userId = await profileReader.FindUserIdAsync(username, cancellationToken);

        return (userId is not null, userId);
    }
}
