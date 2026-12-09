using System.Threading;
using System.Threading.Tasks;
using Conduit.Articles.Domain;
using Conduit.Articles.Domain.ValueObjects;
using Conduit.Shared.Application;
using Conduit.Shared.Application.Cqrs;
using Conduit.Shared.Domain;

namespace Conduit.Articles.Application.Commands.DeleteArticle;

public sealed class DeleteArticleHandler(
    IArticlesRepository articlesRepository,
    IUnitOfWork unitOfWork,
    ICurrentUserAccessor currentUserAccessor) : ICommandHandler<DeleteArticleCommand>
{
    public Task<Result<Success>> Handle(DeleteArticleCommand command, CancellationToken cancellationToken) =>
        CurrentUser.Resolve(currentUserAccessor)
            .ThenAsync(async requester =>
            {
                var article = await articlesRepository.GetBySlugAsync(
                    ArticleSlug.Rehydrate(command.Slug),
                    cancellationToken);

                return await article.ToResult(Error.NotFound("Article.NotFound", "The article does not exist."))
                    .Then(a => a.Delete(requester).Map(_ => a))
                    .DoAsync(async a =>
                    {
                        // The article's comments and favorites are removed by the handlers of its
                        // ArticleDeletedDomainEvent - see DomainEventHandlers/ArticleDeleted.
                        articlesRepository.Remove(a);
                        await unitOfWork.SaveChangesAsync(cancellationToken);
                    })
                    .Then(_ => Result.Success);
            });
}
