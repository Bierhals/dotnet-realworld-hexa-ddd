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
            authorId = await profileReader.FindUserIdAsync(query.Author, cancellationToken);
            if (authorId is null)
            {
                return Empty;
            }
        }

        Guid? favoritedById = null;
        if (!string.IsNullOrWhiteSpace(query.FavoritedBy))
        {
            favoritedById = await profileReader.FindUserIdAsync(query.FavoritedBy, cancellationToken);
            if (favoritedById is null)
            {
                return Empty;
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

}
