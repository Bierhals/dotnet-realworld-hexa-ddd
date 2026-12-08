using System;
using System.Threading;
using System.Threading.Tasks;
using Conduit.Identity.Application.Commands.UpdateUser;
using Conduit.Identity.Application.UnitTests.TestDoubles;
using Conduit.Identity.Domain;
using Conduit.Identity.Domain.ValueObjects;
using Conduit.Shared.Application.Optional;
using Shouldly;

namespace Conduit.Identity.Application.UnitTests.Commands.UpdateUser;

public class UpdateUserHandlerTests
{
    private static readonly DateTimeOffset Now = new(2026, 12, 8, 12, 0, 0, TimeSpan.Zero);

    [Fact]
    public async Task Updating_only_the_bio_leaves_other_fields_untouched()
    {
        var user = RegisterUser(email: "jake@jake.jake", username: "jake", password: "hashed-password");
        var usersRepository = new FakeUsersRepository();
        usersRepository.Add(user);
        var handler = CreateHandler(usersRepository, currentUsername: "jake");
        var command = new UpdateUserCommand { Bio = new Optional<string?>("I work at statefarm") };

        var result = await handler.Handle(command, CancellationToken.None);

        result.IsError.ShouldBeFalse();
        user.Bio.ShouldBe("I work at statefarm");
        user.Username.Value.ShouldBe("jake");
        user.Email.Value.ShouldBe("jake@jake.jake");
        user.PasswordHash.ShouldBe("hashed-password");
    }

    [Fact]
    public async Task Updating_the_username_to_a_unique_value_succeeds()
    {
        var user = RegisterUser(email: "jake@jake.jake", username: "jake", password: "hashed-password");
        var usersRepository = new FakeUsersRepository();
        usersRepository.Add(user);
        var handler = CreateHandler(usersRepository, currentUsername: "jake");
        var command = new UpdateUserCommand { Username = new Optional<string>("jakey") };

        var result = await handler.Handle(command, CancellationToken.None);

        result.IsError.ShouldBeFalse();
        user.Username.Value.ShouldBe("jakey");
    }

    [Fact]
    public async Task Updating_the_username_to_one_already_taken_fails()
    {
        var user = RegisterUser(email: "jake@jake.jake", username: "jake", password: "hashed-password");
        var otherUser = RegisterUser(email: "john@jake.jake", username: "john", password: "hashed-password");
        var usersRepository = new FakeUsersRepository();
        usersRepository.Add(user);
        usersRepository.Add(otherUser);
        var handler = CreateHandler(usersRepository, currentUsername: "jake");
        var command = new UpdateUserCommand { Username = new Optional<string>("john") };

        var result = await handler.Handle(command, CancellationToken.None);

        result.IsError.ShouldBeTrue();
        result.FirstError.Code.ShouldBe("User.NotUniqueUsername");
        user.Username.Value.ShouldBe("jake");
    }

    [Fact]
    public async Task Updating_the_email_to_one_already_taken_fails()
    {
        var user = RegisterUser(email: "jake@jake.jake", username: "jake", password: "hashed-password");
        var otherUser = RegisterUser(email: "john@jake.jake", username: "john", password: "hashed-password");
        var usersRepository = new FakeUsersRepository();
        usersRepository.Add(user);
        usersRepository.Add(otherUser);
        var handler = CreateHandler(usersRepository, currentUsername: "jake");
        var command = new UpdateUserCommand { Email = new Optional<string>("john@jake.jake") };

        var result = await handler.Handle(command, CancellationToken.None);

        result.IsError.ShouldBeTrue();
        result.FirstError.Code.ShouldBe("User.NotUniqueEmail");
        user.Email.Value.ShouldBe("jake@jake.jake");
    }

    [Fact]
    public async Task Updating_the_password_stores_a_newly_hashed_value()
    {
        var user = RegisterUser(email: "jake@jake.jake", username: "jake", password: "hashed-password");
        var usersRepository = new FakeUsersRepository();
        usersRepository.Add(user);
        var handler = CreateHandler(usersRepository, currentUsername: "jake");
        var command = new UpdateUserCommand { Password = new Optional<string>("new-password") };

        var result = await handler.Handle(command, CancellationToken.None);

        result.IsError.ShouldBeFalse();
        user.PasswordHash.ShouldBe("hashed:new-password");
    }

    [Fact]
    public async Task Setting_the_image_to_null_clears_the_previous_image()
    {
        var user = RegisterUser(email: "jake@jake.jake", username: "jake", password: "hashed-password");
        user.ChangeImage(UserImage.Create("https://example.com/avatar.png").Value);
        var usersRepository = new FakeUsersRepository();
        usersRepository.Add(user);
        var handler = CreateHandler(usersRepository, currentUsername: "jake");
        var command = new UpdateUserCommand { Image = new Optional<string?>(null) };

        var result = await handler.Handle(command, CancellationToken.None);

        result.IsError.ShouldBeFalse();
        user.Image.ShouldBeNull();
    }

    [Fact]
    public async Task Setting_the_image_to_an_invalid_url_fails_validation()
    {
        var user = RegisterUser(email: "jake@jake.jake", username: "jake", password: "hashed-password");
        var usersRepository = new FakeUsersRepository();
        usersRepository.Add(user);
        var handler = CreateHandler(usersRepository, currentUsername: "jake");
        var command = new UpdateUserCommand { Image = new Optional<string?>("not-a-url") };

        var result = await handler.Handle(command, CancellationToken.None);

        result.IsError.ShouldBeTrue();
        user.Image.ShouldBeNull();
    }

    [Fact]
    public async Task Fields_left_unspecified_are_not_changed()
    {
        var user = RegisterUser(email: "jake@jake.jake", username: "jake", password: "hashed-password");
        var usersRepository = new FakeUsersRepository();
        usersRepository.Add(user);
        var handler = CreateHandler(usersRepository, currentUsername: "jake");
        var command = new UpdateUserCommand();

        var result = await handler.Handle(command, CancellationToken.None);

        result.IsError.ShouldBeFalse();
        user.Username.Value.ShouldBe("jake");
        user.Email.Value.ShouldBe("jake@jake.jake");
        user.PasswordHash.ShouldBe("hashed-password");
        user.Bio.ShouldBeNull();
        user.Image.ShouldBeNull();
    }

    [Fact]
    public async Task Updating_the_username_locks_the_previous_one()
    {
        var user = RegisterUser(email: "jake@jake.jake", username: "jake", password: "hashed-password");
        var usersRepository = new FakeUsersRepository();
        usersRepository.Add(user);
        var releasedUsernames = new FakeReleasedUsernamesRepository();
        var handler = CreateHandler(usersRepository, currentUsername: "jake", releasedUsernames);
        var command = new UpdateUserCommand { Username = new Optional<string>("jakey") };

        var result = await handler.Handle(command, CancellationToken.None);

        result.IsError.ShouldBeFalse();
        var released = releasedUsernames.ReleasedUsernames.ShouldHaveSingleItem();
        released.Id.Value.ShouldBe("jake");
        released.ReleasedAtUtc.ShouldBe(Now.UtcDateTime);
    }

    [Fact]
    public async Task Updating_the_username_to_a_recently_released_one_fails()
    {
        var user = RegisterUser(email: "jake@jake.jake", username: "jake", password: "hashed-password");
        var usersRepository = new FakeUsersRepository();
        usersRepository.Add(user);
        var releasedUsernames = new FakeReleasedUsernamesRepository();
        await releasedUsernames.AddAsync(ReleasedUsername.Release(Username.Create("john").Value, Now.UtcDateTime.AddHours(-1)), CancellationToken.None);
        var handler = CreateHandler(usersRepository, currentUsername: "jake", releasedUsernames);
        var command = new UpdateUserCommand { Username = new Optional<string>("john") };

        var result = await handler.Handle(command, CancellationToken.None);

        result.IsError.ShouldBeTrue();
        result.FirstError.Code.ShouldBe("User.UsernameRecentlyReleased");
        user.Username.Value.ShouldBe("jake");
    }

    [Fact]
    public async Task Updating_the_username_twice_within_the_lock_period_fails_and_leaves_the_first_rename_in_place()
    {
        var user = RegisterUser(email: "jake@jake.jake", username: "jake", password: "hashed-password");
        var usersRepository = new FakeUsersRepository();
        usersRepository.Add(user);
        var releasedUsernames = new FakeReleasedUsernamesRepository();
        var timeProvider = new StubTimeProvider(Now);
        var firstHandler = CreateHandler(usersRepository, currentUsername: "jake", releasedUsernames, timeProvider);
        await firstHandler.Handle(new UpdateUserCommand { Username = new Optional<string>("jakey") }, CancellationToken.None);
        timeProvider.UtcNow = Now.AddHours(23);
        var secondHandler = CreateHandler(usersRepository, currentUsername: "jakey", releasedUsernames, timeProvider);

        var result = await secondHandler.Handle(new UpdateUserCommand { Username = new Optional<string>("jacob") }, CancellationToken.None);

        result.IsError.ShouldBeTrue();
        result.FirstError.Code.ShouldBe("User.UsernameChangedTooRecently");
        user.Username.Value.ShouldBe("jakey");
        releasedUsernames.ReleasedUsernames.ShouldHaveSingleItem().Id.Value.ShouldBe("jake");
    }

    [Fact]
    public async Task Updating_other_fields_does_not_lock_the_username()
    {
        var user = RegisterUser(email: "jake@jake.jake", username: "jake", password: "hashed-password");
        var usersRepository = new FakeUsersRepository();
        usersRepository.Add(user);
        var releasedUsernames = new FakeReleasedUsernamesRepository();
        var handler = CreateHandler(usersRepository, currentUsername: "jake", releasedUsernames);
        var command = new UpdateUserCommand { Bio = new Optional<string?>("I work at statefarm") };

        var result = await handler.Handle(command, CancellationToken.None);

        result.IsError.ShouldBeFalse();
        releasedUsernames.ReleasedUsernames.ShouldBeEmpty();
        user.UsernameChangedAtUtc.ShouldBeNull();
    }

    private static UpdateUserHandler CreateHandler(
        FakeUsersRepository usersRepository,
        string? currentUsername,
        FakeReleasedUsernamesRepository? releasedUsernames = null,
        StubTimeProvider? timeProvider = null) =>
        new(
            new StubCurrentUserAccessor(currentUsername),
            new FakeUnitOfWork(),
            usersRepository,
            new(usersRepository),
            new(usersRepository),
            new(releasedUsernames ?? new FakeReleasedUsernamesRepository()),
            new FakePasswordHasher(),
            new UsernameChangeOptions(),
            timeProvider ?? new StubTimeProvider(Now));

    private static User RegisterUser(string email, string username, string password) =>
        User.RegisterNewUser(UserEmail.Create(email).Value, Username.Create(username).Value, password);
}
