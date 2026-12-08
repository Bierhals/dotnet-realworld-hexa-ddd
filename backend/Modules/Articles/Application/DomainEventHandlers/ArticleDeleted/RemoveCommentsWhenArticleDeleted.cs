using System.Threading;
using System.Threading.Tasks;
using Conduit.Articles.Domain;
using Conduit.Articles.Domain.Events;
using Conduit.Shared.Application.DomainEvents;

namespace Conduit.Articles.Application.DomainEventHandlers.ArticleDeleted;

/// <summary>
/// Removes the comments of a deleted article. Idempotent: a second run finds nothing to remove.
/// </summary>
public sealed class RemoveCommentsWhenArticleDeleted(
    ICommentsRepository commentsRepository,
    IUnitOfWork unitOfWork) : IDomainEventHandler<ArticleDeletedDomainEvent>
{
    public async Task Handle(ArticleDeletedDomainEvent domainEvent, CancellationToken cancellationToken)
    {
        await commentsRepository.RemoveAllForArticleAsync(ArticleId.From(domainEvent.ArticleId), cancellationToken);
        await unitOfWork.SaveChangesAsync(cancellationToken);
    }
}
