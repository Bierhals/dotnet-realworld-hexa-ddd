using System;
using System.Collections.Generic;
using System.Threading;
using System.Threading.Tasks;
using Conduit.Shared.Application;
using Conduit.Shared.Application.Cqrs;
using Conduit.Shared.Domain;

namespace Conduit.Articles.Application.Queries.ArticleList;

public sealed class ArticleListHandler(
    IArticlesReadRepository articlesReadRepository,
    IProfileReader profileReader,
    ICurrentUserAccessor currentUserAccessor) : IQueryHandler<ArticleListQuery, ArticleListReadModel>
{
    private static readonly ArticleListReadModel Empty = new([], 0);

    public async Task<Result<ArticleListReadModel>> Handle(ArticleListQuery query, CancellationToken cancellationToken)
    {
        var viewerId = currentUserAccessor.GetCurrentUserId();

        // The API filters by username, but articles refer to their author by id. A username that
        // belongs to no one cannot match any article.
        Guid? authorId = null;
        if (!string.IsNullOrWhiteSpace(query.Author))
        {
            var author = await FindUserIdAsync(query.Author, cancellationToken);
            switch (author)
            {
                case Failed<Guid>(NotFoundError):
                    return Empty;
                case Failed<Guid>(var error):
                    return error;
                case Succeeded<Guid>(var userId):
                    authorId = userId;
                    break;
            }
        }

        Guid? favoritedById = null;
        if (!string.IsNullOrWhiteSpace(query.FavoritedBy))
        {
            var favoritedBy = await FindUserIdAsync(query.FavoritedBy, cancellationToken);
            switch (favoritedBy)
            {
                case Failed<Guid>(NotFoundError):
                    return Empty;
                case Failed<Guid>(var error):
                    return error;
                case Succeeded<Guid>(var userId):
                    favoritedById = userId;
                    break;
            }
        }

        var filter = new ArticleListFilter
        {
            Tag = query.Tag,
            AuthorId = authorId,
            FavoritedById = favoritedById,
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

    private async Task<Result<Guid>> FindUserIdAsync(string username, CancellationToken cancellationToken) =>
        await profileReader.FindUserIdAsync(username, cancellationToken) is { } userId
            ? userId
            : Error.NotFound("User.NotFound", $"No user is named '{username}'.");
}
