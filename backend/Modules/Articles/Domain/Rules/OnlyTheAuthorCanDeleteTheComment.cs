using Conduit.Shared.Domain;

namespace Conduit.Articles.Domain.Rules;

public sealed class OnlyTheAuthorCanDeleteTheComment(UserId author, UserId requester) : IBusinessRule
{
    public Result<Success> Check() =>
        author == requester
            ? Result.Ok()
            : Error.Forbidden("Comment.NotTheAuthor", "Only the author of a comment can delete it.");
}
