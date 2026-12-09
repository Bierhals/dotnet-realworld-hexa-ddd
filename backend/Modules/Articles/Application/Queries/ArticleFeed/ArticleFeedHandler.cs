using System.Threading;
using System.Threading.Tasks;
using Conduit.Shared.Application;
using Conduit.Shared.Application.Cqrs;
using Conduit.Shared.Domain;

namespace Conduit.Articles.Application.Queries.ArticleFeed;

public sealed class ArticleFeedHandler(
    IArticlesReadRepository articlesReadRepository,
    IProfileReader profileReader,
    ICurrentUserAccessor currentUserAccessor) : IQueryHandler<ArticleFeedQuery, ArticleListReadModel>
{
    public Task<Result<ArticleListReadModel>> Handle(ArticleFeedQuery query, CancellationToken cancellationToken) =>
        currentUserAccessor.GetCurrentUserId()
            .ToResult(Error.Unauthorized("Article.FeedRequiresAuthentication", "A feed can only be read by an authenticated user."))
            .MapAsync(async viewerId =>
            {
                var followedAuthorIds = await profileReader.GetFollowedAuthorIdsAsync(viewerId, cancellationToken);

                var filter = new ArticleListFilter
                {
                    AuthorIds = followedAuthorIds,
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
            });
}
