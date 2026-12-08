using System;
using Conduit.Shared.Application;

namespace Conduit.Articles.Application.UnitTests.TestDoubles;

internal sealed class StubCurrentUserAccessor(string? username) : ICurrentUserAccessor
{
    public Guid? GetCurrentUserId() => username is null ? null : TestUsers.Id(username);
}
