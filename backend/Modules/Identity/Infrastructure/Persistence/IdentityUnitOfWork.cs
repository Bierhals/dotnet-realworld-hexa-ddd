using System.Threading;
using System.Threading.Tasks;
using Conduit.Identity.Application;
using Conduit.Identity.Infrastructure.Messaging;
using Conduit.Shared.Application.DomainEvents;
using Conduit.Shared.Infrastructure.Messaging;
using Microsoft.Extensions.Logging;
using Wolverine.EntityFrameworkCore;

namespace Conduit.Identity.Infrastructure.Persistence;

/// <summary>
/// Saves through Wolverine's outbox so that the user change and the events it raised commit
/// together. The DbContext does not implement IUnitOfWork itself: Wolverine has to own the save
/// call, and injecting the outbox into the context would be a dependency cycle.
/// </summary>
internal sealed class IdentityUnitOfWork(
    IdentityDbContext context,
    IDbContextOutbox<IdentityDbContext> outbox,
    DomainEventHandlerRegistry handlerRegistry,
    ILogger<IdentityUnitOfWork> logger) : IUnitOfWork
{
    public Task SaveChangesAsync(CancellationToken ct) =>
        outbox.SaveChangesAndPublishEventsAsync(
            context, IdentityIntegrationEventTranslator.Translate, handlerRegistry, logger, ct);
}
