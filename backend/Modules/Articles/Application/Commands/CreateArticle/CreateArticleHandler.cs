using System;
using System.Threading;
using System.Threading.Tasks;
using Conduit.Articles.Domain;
using Conduit.Articles.Domain.ValueObjects;
using Conduit.Shared.Application;
using Conduit.Shared.Application.Cqrs;
using Conduit.Shared.Domain;

namespace Conduit.Articles.Application.Commands.CreateArticle;

public sealed class CreateArticleHandler(
    IArticlesRepository articlesRepository,
    IUnitOfWork unitOfWork,
    ICurrentUserAccessor currentUserAccessor) : ICommandHandler<CreateArticleCommand, string>
{
    public async Task<Result<string>> Handle(CreateArticleCommand command, CancellationToken cancellationToken)
    {
        if (!CurrentUser.Resolve(currentUserAccessor).TryGetValue(out var author, out var error))
        {
            return error;
        }

        if (!ArticleTitle.Create(command.Title).TryGetValue(out var title, out error))
        {
            return error;
        }

        if (!ArticleDescription.Create(command.Description).TryGetValue(out var description, out error))
        {
            return error;
        }

        if (!ArticleBody.Create(command.Body).TryGetValue(out var body, out error))
        {
            return error;
        }

        if (!TagNameList.Create(command.TagList).TryGetValue(out var tagNames, out error))
        {
            return error;
        }

        var article = Article.Publish(
            author,
            title,
            description,
            body,
            tagNames,
            DateTime.UtcNow);

        articlesRepository.Add(article);
        await unitOfWork.SaveChangesAsync(cancellationToken);

        return article.Slug.Value;
    }
}
