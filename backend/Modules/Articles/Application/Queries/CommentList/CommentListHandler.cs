using System.Collections.Generic;
using System.Threading;
using System.Threading.Tasks;
using Conduit.Shared.Application;
using Conduit.Shared.Application.Cqrs;
using Conduit.Shared.Domain;

namespace Conduit.Articles.Application.Queries.CommentList;

public sealed class CommentListHandler(
    IArticlesReadRepository articlesReadRepository,
    IProfileReader profileReader,
    ICurrentUserAccessor currentUserAccessor)
    : IQueryHandler<CommentListQuery, IReadOnlyCollection<CommentReadModel>>
{
    public async Task<Result<IReadOnlyCollection<CommentReadModel>>> Handle(
        CommentListQuery query,
        CancellationToken cancellationToken)
    {
        var comments = await articlesReadRepository.GetCommentsAsync(query.Slug, cancellationToken);

        return await comments.ToResult(Error.NotFound("Article.NotFound", "The article does not exist."))
            .MapAsync(async c => await AuthorProfileResolver.ToReadModelsAsync(
                c,
                profileReader,
                currentUserAccessor.GetCurrentUserId(),
                cancellationToken));
    }
}
