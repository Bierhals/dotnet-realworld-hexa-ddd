using System;
using System.Collections.Concurrent;
using Conduit.Articles.Domain;

namespace Conduit.Articles.Application.UnitTests.TestDoubles;

/// <summary>
/// Gives each named test user a stable id, so tests can keep talking about "alice" and "bob".
/// </summary>
internal static class TestUsers
{
    private static readonly ConcurrentDictionary<string, Guid> Ids = new();

    public static Guid Id(string name) => Ids.GetOrAdd(name, _ => Guid.NewGuid());

    public static UserId UserId(string name) => Domain.UserId.From(Id(name));
}
