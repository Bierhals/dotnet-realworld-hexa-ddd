using Conduit.Identity.Contracts.Queries;
using Conduit.Identity.Domain.ValueObjects;
using Shouldly;

namespace Conduit.Identity.Application.UnitTests.Queries.Profile;

/// <summary>
/// Other modules show <see cref="ProfileDto.Unknown"/> for a user id without an account. Its
/// username must never belong to a real account, whatever the username rules become.
/// </summary>
public class UnknownProfileTests
{
    [Fact]
    public void The_placeholder_username_cannot_be_taken_by_an_account()
    {
        var result = Username.Create(ProfileDto.UnknownUsername);

        result.IsError.ShouldBeTrue();
    }

    [Fact]
    public void The_placeholder_username_is_url_safe()
    {
        System.Uri.EscapeDataString(ProfileDto.UnknownUsername).ShouldBe(ProfileDto.UnknownUsername);
    }
}
