using System;
using System.Threading;
using System.Threading.Tasks;
using Conduit.Identity.Domain.Services;
using Conduit.Identity.Domain.UnitTests.TestDoubles;
using Conduit.Identity.Domain.ValueObjects;
using Shouldly;

namespace Conduit.Identity.Domain.UnitTests.Services;

public class UsernameReleaseServiceTests
{
    private static readonly DateTime Now = new(2026, 12, 8, 12, 0, 0, DateTimeKind.Utc);
    private static readonly TimeSpan LockPeriod = TimeSpan.FromDays(1);

    [Fact]
    public async Task A_username_that_was_never_released_can_be_taken()
    {
        var service = new UsernameReleaseService(new FakeReleasedUsernamesRepository());

        var result = await service.EnsureCanBeTakenAsync(Username.Create("jake").Value, Now, LockPeriod, CancellationToken.None);

        result.IsError.ShouldBeFalse();
    }

    [Fact]
    public async Task A_freshly_released_username_cannot_be_taken()
    {
        var service = new UsernameReleaseService(new FakeReleasedUsernamesRepository());
        await service.ReleaseAsync(Username.Create("jake").Value, Now, CancellationToken.None);

        var result = await service.EnsureCanBeTakenAsync(Username.Create("jake").Value, Now.AddHours(1), LockPeriod, CancellationToken.None);

        result.IsError.ShouldBeTrue();
        result.FirstError.Code.ShouldBe("User.UsernameRecentlyReleased");
    }

    [Fact]
    public async Task Releasing_a_username_that_was_released_before_keeps_a_single_entry_with_the_new_time()
    {
        var repository = new FakeReleasedUsernamesRepository();
        var service = new UsernameReleaseService(repository);
        var later = Now.AddDays(3);
        await service.ReleaseAsync(Username.Create("jake").Value, Now, CancellationToken.None);

        await service.ReleaseAsync(Username.Create("jake").Value, later, CancellationToken.None);

        repository.ReleasedUsernames.ShouldHaveSingleItem().ReleasedAtUtc.ShouldBe(later);
    }
}
