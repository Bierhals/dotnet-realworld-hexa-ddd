using System.Threading;
using System.Threading.Tasks;
using Conduit.Articles.Domain;
using Conduit.Articles.Domain.Events;
using Conduit.Shared.Application.DomainEvents;

namespace Conduit.Articles.Application.DomainEventHandlers.ArticleDeleted;

/// <summary>
/// Removes the favorites of a deleted article. Idempotent: a second run finds nothing to remove.
/// </summary>
public sealed class RemoveFavoritesWhenArticleDeleted(
    IArticleFavoritesRepository favoritesRepository,
    IUnitOfWork unitOfWork) : IDomainEventHandler<ArticleDeletedDomainEvent>
{
    public async Task Handle(ArticleDeletedDomainEvent domainEvent, CancellationToken cancellationToken)
    {
        await favoritesRepository.RemoveAllForArticleAsync(ArticleId.From(domainEvent.ArticleId), cancellationToken);
        await unitOfWork.SaveChangesAsync(cancellationToken);
    }
}
