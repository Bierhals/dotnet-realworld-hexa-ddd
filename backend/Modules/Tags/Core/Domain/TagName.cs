using Conduit.Shared.Domain.Results;
using Conduit.Tags.Core.Domain.Rules;

namespace Conduit.Tags.Core.Domain;

public sealed record TagName
{
    public string Value { get; }

    private TagName(string value) => Value = value;

    public static Result<TagName> Create(string value)
    {
        var sanitizedValue = value?.Trim() ?? string.Empty;

        if (new TagNameLengthIsInRange(sanitizedValue).Check() is Failure<Success>(var error))
        {
            return error;
        }

        return new TagName(sanitizedValue);
    }

    public static TagName Rehydrate(string value) => new(value);
}
