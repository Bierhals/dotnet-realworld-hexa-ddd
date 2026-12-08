using System;

namespace Conduit.Identity.Application.UnitTests.TestDoubles;

internal sealed class StubTokenGenerator : ITokenGenerator
{
    public string CreateToken(Guid userId) => $"token-for-{userId}";
}
