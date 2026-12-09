using Conduit.Articles.Domain.Rules;
using Conduit.Shared.Domain;

namespace Conduit.Articles.Domain.ValueObjects;

public sealed record ArticleBody
{
    public string Value { get; }

    private ArticleBody(string value) => Value = value;

    public static Result<ArticleBody> Create(string value)
    {
        var sanitizedValue = value ?? string.Empty;

        var check = new ArticleBodyIsNotEmpty(sanitizedValue).Check();

        return check.Map(_ => new ArticleBody(sanitizedValue));
    }

    public static ArticleBody Rehydrate(string value) => new(value);
}
