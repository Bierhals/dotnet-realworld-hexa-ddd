using System;
using System.Collections.Generic;
using System.Threading;
using System.Threading.Tasks;
using Conduit.Articles.Domain;
using Conduit.Articles.Domain.ValueObjects;
using Conduit.Shared.Application;
using Conduit.Shared.Application.Cqrs;
using Conduit.Shared.Application.Optional;
using Conduit.Shared.Domain;

namespace Conduit.Articles.Application.Commands.EditArticle;

public sealed class EditArticleHandler(
    IArticlesRepository articlesRepository,
    IUnitOfWork unitOfWork,
    ICurrentUserAccessor currentUserAccessor) : ICommandHandler<EditArticleCommand, string>
{
    public Task<Result<string>> Handle(EditArticleCommand command, CancellationToken cancellationToken) =>
        CurrentUser.Resolve(currentUserAccessor)
            .ThenAsync(async editor =>
            {
                var article = await articlesRepository.GetBySlugAsync(
                    ArticleSlug.Rehydrate(command.Slug),
                    cancellationToken);

                return await article.ToResult(Error.NotFound("Article.NotFound", "The article does not exist."))
                    .ThenAsync(a => ApplyEditAsync(a, editor, command, cancellationToken));
            });

    private async Task<Result<string>> ApplyEditAsync(
        Article article,
        UserId editor,
        EditArticleCommand command,
        CancellationToken cancellationToken)
    {
        ArticleTitle? title = null;
        if (command.Title.IsSpecified)
        {
            if (!ArticleTitle.Create(command.Title.Value).TryGetValue(out var created, out var error))
            {
                return error;
            }

            title = created;
        }

        ArticleDescription? description = null;
        if (command.Description.IsSpecified)
        {
            if (!ArticleDescription.Create(command.Description.Value).TryGetValue(out var created, out var error))
            {
                return error;
            }

            description = created;
        }

        ArticleBody? body = null;
        if (command.Body.IsSpecified)
        {
            if (!ArticleBody.Create(command.Body.Value).TryGetValue(out var created, out var error))
            {
                return error;
            }

            body = created;
        }

        List<TagName>? tagNames = null;
        if (command.TagList.IsSpecified)
        {
            if (!TagNameList.Create(command.TagList.Value).TryGetValue(out var created, out var error))
            {
                return error;
            }

            tagNames = created;
        }

        return await article.Edit(editor, title, description, body, tagNames, DateTime.UtcNow)
            .DoAsync(_ => unitOfWork.SaveChangesAsync(cancellationToken))
            .Map(_ => article.Slug.Value);
    }
}
