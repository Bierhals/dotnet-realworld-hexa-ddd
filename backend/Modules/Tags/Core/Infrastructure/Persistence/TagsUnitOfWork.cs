using System.Threading;
using System.Threading.Tasks;
using Conduit.Shared.Application.DomainEvents;
using Conduit.Shared.Infrastructure.Messaging;
using Conduit.Tags.Core.Application;
using Conduit.Tags.Core.Infrastructure.Messaging;
using Microsoft.Extensions.Logging;
using Wolverine.EntityFrameworkCore;

namespace Conduit.Tags.Core.Infrastructure.Persistence;

/// <summary>
/// Saves through Wolverine's outbox so that the tag change and the events it raised commit
/// together. The DbContext does not implement IUnitOfWork itself: Wolverine has to own the save
/// call, and injecting the outbox into the context would be a dependency cycle.
/// </summary>
public sealed class TagsUnitOfWork(
    TagsDbContext context,
    IDbContextOutbox<TagsDbContext> outbox,
    DomainEventHandlerRegistry handlerRegistry,
    ILogger<TagsUnitOfWork> logger) : IUnitOfWork
{
    public Task SaveChangesAsync(CancellationToken cancellationToken = default) =>
        outbox.SaveChangesAndPublishEventsAsync(
            context, TagsIntegrationEventTranslator.Translate, handlerRegistry, logger, cancellationToken);
}
