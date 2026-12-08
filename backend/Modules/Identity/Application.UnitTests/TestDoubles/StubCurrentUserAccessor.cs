using System;
using System.Linq;
using Conduit.Shared.Application;

namespace Conduit.Identity.Application.UnitTests.TestDoubles;

internal sealed class StubCurrentUserAccessor(Guid? userId) : ICurrentUserAccessor
{
    public Guid? GetCurrentUserId() => userId;

    /// <summary>
    /// Signs in as the user with the given username, or as nobody for <c>null</c>.
    /// </summary>
    public static StubCurrentUserAccessor SignedInAs(FakeUsersRepository usersRepository, string? username) =>
        new(username is null ? null : usersRepository.Users.Single(u => u.Username.Value == username).Id.Value);
}
