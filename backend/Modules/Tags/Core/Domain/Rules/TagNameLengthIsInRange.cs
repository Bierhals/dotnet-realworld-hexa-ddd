using Conduit.Shared.Domain.Results;

namespace Conduit.Tags.Core.Domain.Rules;

public sealed class TagNameLengthIsInRange(string tagName)
{
    public const int MaximumLength = 64;

    public Result<Success> Check()
    {
        if (string.IsNullOrWhiteSpace(tagName))
        {
            return new ValidationError("Tag.NameRequired", "A tag name must not be empty.");
        }

        if (tagName.Length > MaximumLength)
        {
            return new ValidationError("Tag.NameTooLong", $"A tag name must not be longer than {MaximumLength} characters.");
        }

        return new Success();
    }
}
