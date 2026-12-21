using Conduit.Shared.Domain;

namespace Conduit.Articles.Domain.Rules;

public sealed class OnlyTheAuthorCanChangeTheArticle(UserId author, UserId requester) : IBusinessRule
{
    public Result<Success> Check() =>
        author == requester
            ? Result.Success
            : Error.Forbidden("Article.NotTheAuthor", "Only the author of an article can change or delete it.");
}
