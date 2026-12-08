using System.Threading;
using System.Threading.Tasks;
using Conduit.Shared.Application;
using Conduit.Shared.Application.Cqrs;
using ErrorOr;

namespace Conduit.Articles.Application.Queries.ArticleFeed;

public sealed class ArticleFeedHandler(
    IArticlesReadRepository articlesReadRepository,
    IProfileReader profileReader,
    ICurrentUserAccessor currentUserAccessor) : IQueryHandler<ArticleFeedQuery, ArticleListReadModel>
{
    public Task<ErrorOr<ArticleListReadModel>> Handle(ArticleFeedQuery query, CancellationToken cancellationToken) =>
        currentUserAccessor.GetCurrentUserId()
            .ToErrorOr(Error.Unauthorized("Article.FeedRequiresAuthentication", "A feed can only be read by an authenticated user."))
            .ThenAsync(async viewerId =>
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
