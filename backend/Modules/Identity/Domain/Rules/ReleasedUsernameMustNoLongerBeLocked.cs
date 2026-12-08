using System;
using Conduit.Shared.Domain;
using ErrorOr;

namespace Conduit.Identity.Domain.Rules;

public sealed class ReleasedUsernameMustNoLongerBeLocked : IBusinessRule
{
    private readonly DateTime? _releasedAtUtc;
    private readonly DateTime _nowUtc;
    private readonly TimeSpan _lockPeriod;

    public ReleasedUsernameMustNoLongerBeLocked(DateTime? releasedAtUtc, DateTime nowUtc, TimeSpan lockPeriod)
    {
        _releasedAtUtc = releasedAtUtc;
        _nowUtc = nowUtc;
        _lockPeriod = lockPeriod;
    }

    public ErrorOr<Success> Check()
    {
        return _releasedAtUtc is { } releasedAtUtc && _nowUtc < releasedAtUtc + _lockPeriod
            ? Error.Validation("User.UsernameRecentlyReleased", "This username was given up recently and cannot be taken yet.")
            : Result.Success;
    }
}
