using System;
using System.Threading;
using System.Threading.Tasks;
using Conduit.Articles.Contracts.Events;
using Conduit.Shared.Application.Cqrs;
using Conduit.Shared.Domain;
using Conduit.Tags.Core.Application.Commands.RemoveArticleTags;
using Conduit.Tags.Core.Application.Commands.UpdateArticleTags;
using Microsoft.EntityFrameworkCore;
using Wolverine.Attributes;
using Wolverine.ErrorHandling;
using Wolverine.Runtime.Handlers;

namespace Conduit.Tags.Core.Infrastructure.Messaging;

/// <summary>
/// Keeps the tag catalog in step with the articles that use its tags. A driving adapter like an
/// endpoint: it translates another module's integration events into calls against this module's
/// own application layer. It uses the module's command handlers directly.
/// </summary>
/// <remarks>
/// The command handlers commit through the module's unit of work, which owns the transaction, so
/// Wolverine's automatic transaction around this handler is switched off - it would fight over the
/// connection. Delivery is therefore at-least-once. That is harmless: the record of what each
/// article used is saved together with the catalog, and an event that is not newer than that
/// record changes nothing.
/// </remarks>
[NonTransactional]
public sealed class ArticleEventsConsumer(
    ICommandHandler<UpdateArticleTagsCommand> updateArticleTags,
    ICommandHandler<RemoveArticleTagsCommand> removeArticleTags)
{
    // Articles that share a popular tag are handled at the same time and race for its reference
    // count, and the first articles with a new tag race to create it. Whoever loses fails with a
    // concurrency conflict or a unique violation and has to start over against the new state, which
    // takes more rounds the more of them there are. The host's general policy of three retries is
    // too few for that, so these handlers get a longer ladder of their own before a message is
    // given up on and dead-lettered.
    public static void Configure(HandlerChain chain) =>
        chain.OnException<DbUpdateException>().RetryWithCooldown(
            TimeSpan.FromMilliseconds(25),
            TimeSpan.FromMilliseconds(50),
            TimeSpan.FromMilliseconds(100),
            TimeSpan.FromMilliseconds(150),
            TimeSpan.FromMilliseconds(250),
            TimeSpan.FromMilliseconds(400),
            TimeSpan.FromMilliseconds(600),
            TimeSpan.FromMilliseconds(900),
            TimeSpan.FromMilliseconds(1300),
            TimeSpan.FromMilliseconds(2000));

    public async Task Handle(ArticlePublished message, CancellationToken cancellationToken) =>
        await Update(message.Article, cancellationToken);

    public async Task Handle(ArticleEdited message, CancellationToken cancellationToken) =>
        await Update(message.Article, cancellationToken);

    public async Task Handle(ArticleDeleted message, CancellationToken cancellationToken) =>
        ThrowIfFailed(await removeArticleTags.Handle(
            new RemoveArticleTagsCommand { ArticleId = message.ArticleId, Revision = message.Revision },
            cancellationToken));

    private async Task Update(ArticleSnapshot article, CancellationToken cancellationToken) =>
        ThrowIfFailed(await updateArticleTags.Handle(
            new UpdateArticleTagsCommand
            {
                ArticleId = article.Id,
                Revision = article.Revision,
                TagNames = article.Tags,
            },
            cancellationToken));

    // The Articles module validated the names already, so a failure here is not something the
    // sender can fix: throwing hands the message to Wolverine's retry and dead-letter handling.
    private static void ThrowIfFailed(Result<Success> result)
    {
        if (result is Result.Failed<Success>(var error))
        {
            throw new InvalidOperationException(
                $"The tag catalog rejected the tags of an article: {error.Description}");
        }
    }
}
