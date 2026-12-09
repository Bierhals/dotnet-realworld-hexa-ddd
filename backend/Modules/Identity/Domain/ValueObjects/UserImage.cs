using Conduit.Identity.Domain.Rules;
using Conduit.Shared.Domain;

namespace Conduit.Identity.Domain.ValueObjects;

public sealed record UserImage
{
    public string Value { get; }
    private UserImage(string value) => Value = value;

    public static Result<UserImage> Create(string value)
    {
        var sanitizedValue = value.Trim();

        return new UserImageUrlIsWellFormed(sanitizedValue).Check()
            .Then(_ => new UserImageUrlLengthIsInRange(sanitizedValue).Check())
            .Map(_ => new UserImage(sanitizedValue));
    }

    public static UserImage Rehydrate(string value) => new(value);
}
