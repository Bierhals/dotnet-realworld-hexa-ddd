using Conduit.Identity.Domain.Rules;
using Conduit.Shared.Domain;

namespace Conduit.Identity.Domain.ValueObjects;

public sealed record Username
{
    public string Value { get; }
    private Username(string value) => Value = value;

    public static Result<Username> Create(string value)
    {
        var sanitizedValue = value.Trim();

        return new UsernameContainsOnlyAllowedCharacters(sanitizedValue).Check()
            .Then(_ => new UsernameLengthIsInRange(sanitizedValue).Check())
            .Map(_ => new Username(sanitizedValue));
    }

    public static Username Rehydrate(string value) => new(value);
}
