using System.Threading;
using System.Threading.Tasks;
using Conduit.Articles.Domain;
using Conduit.Articles.Domain.Events;
using Conduit.Shared.Application.DomainEvents;

namespace Conduit.Articles.Application.DomainEventHandlers.ArticleDeleted;

/// <summary>
/// Removes the favorites of a deleted article. They are aggregates of their own without a foreign key
/// to the article, so the database does not cascade. A second run finds nothing to remove.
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
