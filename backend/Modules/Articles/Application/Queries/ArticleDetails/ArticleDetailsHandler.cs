using System.Linq;
using System.Threading;
using System.Threading.Tasks;
using Conduit.Shared.Application;
using Conduit.Shared.Application.Cqrs;
using Conduit.Shared.Domain;

namespace Conduit.Articles.Application.Queries.ArticleDetails;

public sealed class ArticleDetailsHandler(
    IArticlesReadRepository articlesReadRepository,
    IProfileReader profileReader,
    ICurrentUserAccessor currentUserAccessor) : IQueryHandler<ArticleDetailsQuery, ArticleReadModel>
{
    public async Task<Result<ArticleReadModel>> Handle(ArticleDetailsQuery query, CancellationToken cancellationToken)
    {
        var viewerId = currentUserAccessor.GetCurrentUserId();
        var article = await articlesReadRepository.GetBySlugAsync(query.Slug, viewerId, cancellationToken);

        return await article.ToResult(Error.NotFound("Article.NotFound", "The article does not exist."))
            .MapAsync(async a => (await AuthorProfileResolver.ToReadModelsAsync(
                [a],
                profileReader,
                viewerId,
                cancellationToken)).First());
    }
}
