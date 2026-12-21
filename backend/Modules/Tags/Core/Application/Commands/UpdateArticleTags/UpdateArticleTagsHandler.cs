using System.Threading;
using System.Threading.Tasks;
using Conduit.Shared.Application.Cqrs;
using Conduit.Shared.Domain;
using Conduit.Tags.Core.Domain;

namespace Conduit.Tags.Core.Application.Commands.UpdateArticleTags;

public sealed class UpdateArticleTagsHandler(
    IArticleTagUsageRepository usageRepository,
    TagReferenceCounter tagReferenceCounter,
    IUnitOfWork unitOfWork) : ICommandHandler<UpdateArticleTagsCommand>
{
    public async Task<Result<Success>> Handle(UpdateArticleTagsCommand command, CancellationToken cancellationToken)
    {
        if (!TagReferenceCounter.ParseNames(command.TagNames).TryGetValue(out var names, out var error))
        {
            return error;
        }

        var usage = await usageRepository.GetAsync(command.ArticleId, cancellationToken);
        if (usage is null)
        {
            usage = ArticleTagUsage.Start(command.ArticleId);
            usageRepository.Add(usage);
        }

        // Nothing to do for a state that is not newer than the one already known.
        if (usage.Update(command.Revision, names) is not { } change)
        {
            return Result.Success;
        }

        if (await tagReferenceCounter.ApplyAsync(change, cancellationToken) is Result.Failed<Success>(var applyError))
        {
            return applyError;
        }

        await unitOfWork.SaveChangesAsync(cancellationToken);

        return Result.Success;
    }
}
