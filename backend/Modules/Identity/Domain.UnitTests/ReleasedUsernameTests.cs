using System;
using Conduit.Identity.Domain.ValueObjects;
using Shouldly;

namespace Conduit.Identity.Domain.UnitTests;

public class ReleasedUsernameTests
{
    private static readonly DateTime Now = new(2026, 12, 8, 12, 0, 0, DateTimeKind.Utc);
    private static readonly TimeSpan LockPeriod = TimeSpan.FromDays(1);

    [Fact]
    public void A_released_username_cannot_be_taken_within_the_lock_period()
    {
        var released = ReleasedUsername.Release(Username.Create("jake").Value, Now);

        var result = released.EnsureCanBeTaken(Now + LockPeriod - TimeSpan.FromSeconds(1), LockPeriod);

        result.IsError.ShouldBeTrue();
        result.FirstError.Code.ShouldBe("User.UsernameRecentlyReleased");
    }

    [Fact]
    public void A_released_username_can_be_taken_once_the_lock_period_has_passed()
    {
        var released = ReleasedUsername.Release(Username.Create("jake").Value, Now);

        var result = released.EnsureCanBeTaken(Now + LockPeriod, LockPeriod);

        result.IsError.ShouldBeFalse();
    }

    [Fact]
    public void Releasing_a_username_again_restarts_its_lock_period()
    {
        var released = ReleasedUsername.Release(Username.Create("jake").Value, Now);
        var later = Now + TimeSpan.FromDays(3);

        released.ReleaseAgain(later);

        released.ReleasedAtUtc.ShouldBe(later);
        released.EnsureCanBeTaken(later + TimeSpan.FromHours(1), LockPeriod).IsError.ShouldBeTrue();
    }
}
