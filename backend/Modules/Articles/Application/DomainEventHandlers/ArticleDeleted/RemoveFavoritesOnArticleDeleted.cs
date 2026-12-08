using System.Threading;
using System.Threading.Tasks;
using Conduit.Articles.Domain;
using Conduit.Articles.Domain.Events;
using Conduit.Shared.Application.DomainEvents;

namespace Conduit.Articles.Application.DomainEventHandlers.ArticleDeleted;

/// <summary>
/// A favorite cannot outlive the article it points at. Favorites are aggregates of their own and
/// are deliberately independent of the article in the database, so nothing cascades: this reaction
/// removes them once the deletion is committed. Running it again finds nothing left to remove.
/// </summary>
public sealed class RemoveFavoritesOnArticleDeleted(
    IArticleFavoritesRepository favoritesRepository,
    IUnitOfWork unitOfWork) : IDomainEventHandler<ArticleDeletedDomainEvent>
{
    public async Task Handle(ArticleDeletedDomainEvent domainEvent, CancellationToken cancellationToken)
    {
        await favoritesRepository.RemoveAllForArticleAsync(ArticleId.From(domainEvent.ArticleId), cancellationToken);
        await unitOfWork.SaveChangesAsync(cancellationToken);
    }
}
