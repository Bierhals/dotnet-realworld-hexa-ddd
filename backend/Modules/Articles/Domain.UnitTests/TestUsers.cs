using System;
using System.Collections.Concurrent;

namespace Conduit.Articles.Domain.UnitTests;

/// <summary>
/// Gives each named test user a stable id, so tests can keep talking about "alice" and "bob".
/// </summary>
internal static class TestUsers
{
    private static readonly ConcurrentDictionary<string, UserId> Ids = new();

    public static UserId Id(string name) => Ids.GetOrAdd(name, _ => UserId.From(Guid.NewGuid()));
}
