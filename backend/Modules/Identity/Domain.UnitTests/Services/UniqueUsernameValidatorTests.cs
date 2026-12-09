using System.Threading;
using System.Threading.Tasks;
using Conduit.Identity.Domain.Services;
using Conduit.Identity.Domain.UnitTests.TestDoubles;
using Conduit.Identity.Domain.ValueObjects;
using Shouldly;

namespace Conduit.Identity.Domain.UnitTests.Services;

public class UniqueUsernameValidatorTests
{
    [Fact]
    public async Task A_username_used_by_no_one_is_unique()
    {
        var validator = new UniqueUsernameValidator(new FakeUsersRepository());

        var result = await validator.IsUniqueAsync(Username.Create("newuser").ShouldSucceed(), ct: CancellationToken.None);

        result.ShouldSucceed();
    }

    [Fact]
    public async Task A_username_already_used_by_another_user_is_not_unique()
    {
        var repository = new FakeUsersRepository();
        repository.Add(User.RegisterNewUser(UserEmail.Create("taken@example.com").ShouldSucceed(), Username.Create("taken").ShouldSucceed(), "hash"));
        var validator = new UniqueUsernameValidator(repository);

        var result = await validator.IsUniqueAsync(Username.Create("taken").ShouldSucceed(), ct: CancellationToken.None);

        result.ShouldFail().Code.ShouldBe("User.NotUniqueUsername");
    }

    [Fact]
    public async Task A_user_keeping_their_own_username_is_not_considered_a_duplicate()
    {
        var repository = new FakeUsersRepository();
        var existingUser = User.RegisterNewUser(UserEmail.Create("me@example.com").ShouldSucceed(), Username.Create("me").ShouldSucceed(), "hash");
        repository.Add(existingUser);
        var validator = new UniqueUsernameValidator(repository);

        var result = await validator.IsUniqueAsync(Username.Create("me").ShouldSucceed(), existingUser.Id, CancellationToken.None);

        result.ShouldSucceed();
    }

    [Fact]
    public async Task A_username_used_by_a_different_user_is_still_a_duplicate_when_excluding_someone_else()
    {
        var repository = new FakeUsersRepository();
        var otherUser = User.RegisterNewUser(UserEmail.Create("taken@example.com").ShouldSucceed(), Username.Create("taken").ShouldSucceed(), "hash");
        repository.Add(otherUser);
        var validator = new UniqueUsernameValidator(repository);

        var result = await validator.IsUniqueAsync(Username.Create("taken").ShouldSucceed(), UserId.New(), CancellationToken.None);

        result.ShouldFail().Code.ShouldBe("User.NotUniqueUsername");
    }
}
