using Conduit.Shared.Domain.Results;

namespace Conduit.Tags.Core.Domain.Rules;

public sealed class TagMustBeReferenced(int referenceCount)
{
    public Result<Success> Check() =>
        referenceCount > 0
            ? new Success()
            : new ValidationError("Tag.NotReferenced", "A tag that is not referenced by anything cannot be released.");
}
