using System;
using System.Collections.Generic;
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
        Guid? authorId = null;
        if (!string.IsNullOrWhiteSpace(query.Author))
        {
            var author = await FindUserIdAsync(query.Author, cancellationToken);
            if (author.IsError)
            {
                return EmptyWhenNotFound(author.Errors);
            }

            authorId = author.Value;
        }

        Guid? favoritedById = null;
        if (!string.IsNullOrWhiteSpace(query.FavoritedBy))
        {
            var favoritedBy = await FindUserIdAsync(query.FavoritedBy, cancellationToken);
            if (favoritedBy.IsError)
            {
                return EmptyWhenNotFound(favoritedBy.Errors);
            }

            favoritedById = favoritedBy.Value;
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

    private async Task<ErrorOr<Guid>> FindUserIdAsync(string username, CancellationToken cancellationToken) =>
        await profileReader.FindUserIdAsync(username, cancellationToken) is { } userId
            ? userId
            : Error.NotFound("User.NotFound", $"No user is named '{username}'.");

    private static ErrorOr<ArticleListReadModel> EmptyWhenNotFound(List<Error> errors) =>
        errors is [{ Type: ErrorType.NotFound }] ? Empty : errors;
}
