using System;
using System.Threading;
using System.Threading.Tasks;
using Conduit.Identity.Application.Queries.CurrentUser;
using Conduit.Identity.Application.UnitTests.TestDoubles;
using Shouldly;

namespace Conduit.Identity.Application.UnitTests.Queries.CurrentUser;

public class CurrentUserHandlerTests
{
    [Fact]
    public async Task Fetching_the_current_user_returns_their_data_with_a_freshly_generated_token()
    {
        var usersReadRepository = new FakeUsersReadRepository();
        var jakeId = usersReadRepository.AddUser(new User
        {
            Username = "jake",
            Email = "jake@jake.jake",
            Bio = "I work at statefarm",
            Image = null,
            Token = "stale-token",
        });
        var handler = new CurrentUserHandler(new StubCurrentUserAccessor(jakeId), usersReadRepository, new StubTokenGenerator());

        var result = await handler.Handle(new CurrentUserQuery(), CancellationToken.None);

        result.ShouldSucceed().Username.ShouldBe("jake");
        result.ShouldSucceed().Email.ShouldBe("jake@jake.jake");
        result.ShouldSucceed().Bio.ShouldBe("I work at statefarm");
        result.ShouldSucceed().Token.ShouldBe($"token-for-{jakeId}");
    }

    [Fact]
    public async Task Fetching_the_current_user_throws_when_there_is_no_current_user()
    {
        var handler = new CurrentUserHandler(new StubCurrentUserAccessor(null), new FakeUsersReadRepository(), new StubTokenGenerator());

        await Should.ThrowAsync<UnauthorizedAccessException>(() => handler.Handle(new CurrentUserQuery(), CancellationToken.None));
    }
}
