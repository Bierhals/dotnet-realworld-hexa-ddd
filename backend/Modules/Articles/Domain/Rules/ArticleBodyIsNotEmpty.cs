using Conduit.Shared.Domain;

namespace Conduit.Articles.Domain.Rules;

public sealed class ArticleBodyIsNotEmpty(string body) : IBusinessRule
{
    public Result<Success> Check() =>
        string.IsNullOrWhiteSpace(body)
            ? Error.Validation("Article.BodyRequired", "An article body must not be empty.")
            : Result.Success;
}
