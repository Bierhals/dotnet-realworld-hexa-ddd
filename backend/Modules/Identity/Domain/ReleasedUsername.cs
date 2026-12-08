using System;
using Conduit.Identity.Domain.Rules;
using Conduit.Identity.Domain.ValueObjects;
using Conduit.Shared.Domain;
using ErrorOr;

namespace Conduit.Identity.Domain;

/// <summary>
/// A username someone gave up by renaming. Other modules store usernames instead of user ids and
/// only learn about a rename once its integration event arrives. Until then they still hold the old
/// name, so nobody may take it over: their catch-up would otherwise rename the newcomer's content
/// as well. The lock ends after a period that comfortably covers the delivery of that event.
/// </summary>
public sealed class ReleasedUsername : AggregateRoot<Username>
{
    public DateTime ReleasedAtUtc { get; private set; }

    private ReleasedUsername() { } // for EF Core

    private ReleasedUsername(Username username, DateTime releasedAtUtc) : base(username) =>
        ReleasedAtUtc = releasedAtUtc;

    public static ReleasedUsername Release(Username username, DateTime nowUtc) => new(username, nowUtc);

    /// <summary>
    /// The name was taken again after its lock had ended, and has now been given up once more.
    /// </summary>
    public void ReleaseAgain(DateTime nowUtc) => ReleasedAtUtc = nowUtc;

    public ErrorOr<Success> EnsureCanBeTaken(DateTime nowUtc, TimeSpan lockPeriod) =>
        new ReleasedUsernameMustNoLongerBeLocked(ReleasedAtUtc, nowUtc, lockPeriod).Check();
}
