using System.Threading;
using System.Threading.Tasks;
using Conduit.Articles.Application;
using Conduit.Articles.Infrastructure.Messaging;
using Conduit.Shared.Application.DomainEvents;
using Conduit.Shared.Infrastructure.Messaging;
using Microsoft.Extensions.Logging;
using Wolverine.EntityFrameworkCore;

namespace Conduit.Articles.Infrastructure.Persistence;

/// <summary>
/// Saves through Wolverine's outbox so that the article change and the events it raised commit
/// together. The DbContext does not implement IUnitOfWork itself: Wolverine has to own the save
/// call, and injecting the outbox into the context would be a dependency cycle.
/// </summary>
internal sealed class ArticlesUnitOfWork(
    ArticlesDbContext context,
    IDbContextOutbox<ArticlesDbContext> outbox,
    DomainEventHandlerRegistry handlerRegistry,
    ILogger<ArticlesUnitOfWork> logger) : IUnitOfWork
{
    public Task SaveChangesAsync(CancellationToken cancellationToken) =>
        outbox.SaveChangesAndPublishEventsAsync(
            context, ArticlesIntegrationEventTranslator.Translate, handlerRegistry, logger, cancellationToken);
}
