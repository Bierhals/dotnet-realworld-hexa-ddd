using System;
using System.Linq;
using System.Threading;
using System.Threading.Tasks;
using Conduit.Articles.Domain;
using Conduit.Articles.Domain.ValueObjects;
using Conduit.Shared.Application;
using Conduit.Shared.Application.Cqrs;
using Conduit.Shared.Domain;

namespace Conduit.Articles.Application.Commands.CreateComment;

public sealed class CreateCommentHandler(
    IArticlesRepository articlesRepository,
    ICommentsRepository commentsRepository,
    IUnitOfWork unitOfWork,
    ICommentNumberGenerator commentNumberGenerator,
    IProfileReader profileReader,
    ICurrentUserAccessor currentUserAccessor) : ICommandHandler<CreateCommentCommand, CommentReadModel>
{
    public async Task<Result<CommentReadModel>> Handle(
        CreateCommentCommand command,
        CancellationToken cancellationToken)
    {
        if (!CurrentUser.Resolve(currentUserAccessor).TryGetValue(out var author, out var error))
        {
            return error;
        }

        if (!CommentBody.Create(command.Body).TryGetValue(out var body, out error))
        {
            return error;
        }

        // Only the article's identity is needed here - a comment is its own aggregate and never
        // goes through the article.
        var articleId = await articlesRepository.GetIdBySlugAsync(
            ArticleSlug.Rehydrate(command.Slug),
            cancellationToken);
        if (articleId is null)
        {
            return Error.NotFound("Article.NotFound", "The article does not exist.");
        }

        var commentId = await commentNumberGenerator.NextAsync(cancellationToken);
        var comment = Comment.Post(commentId, articleId.Value, author, body, DateTime.UtcNow);

        commentsRepository.Add(comment);
        await unitOfWork.SaveChangesAsync(cancellationToken);

        var readModels = await AuthorProfileResolver.ToReadModelsAsync(
            [new CommentProjection(
                comment.Id.Value,
                comment.Body.Value,
                comment.CreatedAtUtc,
                comment.UpdatedAtUtc,
                comment.AuthorId.Value)],
            profileReader,
            author.Value,
            cancellationToken);

        return readModels.First();
    }
}
