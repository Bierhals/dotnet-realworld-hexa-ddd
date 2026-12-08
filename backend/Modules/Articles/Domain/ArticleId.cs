using System;

namespace Conduit.Articles.Domain;

public readonly record struct ArticleId
{
    public Guid Value { get; init; }

    private ArticleId(Guid value) => Value = value;

    public static ArticleId New() => new(Guid.CreateVersion7());

    /// <summary>Restores an id from its string form.</summary>
    public static ArticleId Rehydrate(string value) => new(Guid.Parse(value));

    /// <summary>Restores an id from its Guid, e.g. from a domain event.</summary>
    public static ArticleId From(Guid value) => new(value);
}
