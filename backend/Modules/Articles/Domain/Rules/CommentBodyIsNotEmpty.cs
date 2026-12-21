using Conduit.Shared.Domain;

namespace Conduit.Articles.Domain.Rules;

public sealed class CommentBodyIsNotEmpty(string body) : IBusinessRule
{
    public Result<Success> Check() =>
        string.IsNullOrWhiteSpace(body)
            ? Error.Validation("Comment.BodyRequired", "A comment body must not be empty.")
            : Result.Success;
}
