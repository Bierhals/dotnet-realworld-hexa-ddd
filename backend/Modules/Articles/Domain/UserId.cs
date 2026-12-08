using System;

namespace Conduit.Articles.Domain;

/// <summary>
/// The account that authored or favorited something. Accounts are owned by the Identity module;
/// this module refers to them by their id only, which - unlike the username - never changes.
/// </summary>
public readonly record struct UserId
{
    public Guid Value { get; init; }

    private UserId(Guid value) => Value = value;

    public static UserId From(Guid value) => new(value);
}
