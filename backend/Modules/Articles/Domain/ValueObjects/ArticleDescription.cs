using Conduit.Articles.Domain.Rules;
using Conduit.Shared.Domain;

namespace Conduit.Articles.Domain.ValueObjects;

public sealed record ArticleDescription
{
    public string Value { get; }

    private ArticleDescription(string value) => Value = value;

    public static Result<ArticleDescription> Create(string value)
    {
        var sanitizedValue = value?.Trim() ?? string.Empty;

        var check = new ArticleDescriptionLengthIsInRange(sanitizedValue).Check();

        return check.Map(_ => new ArticleDescription(sanitizedValue));
    }

    public static ArticleDescription Rehydrate(string value) => new(value);
}
