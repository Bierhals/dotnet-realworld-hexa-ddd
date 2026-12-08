using System;
using Conduit.Shared.Domain;
using ErrorOr;

namespace Conduit.Identity.Domain.Rules;

public sealed class UsernameCanOnlyBeChangedOncePerLockPeriod : IBusinessRule
{
    private readonly DateTime? _lastChangedAtUtc;
    private readonly DateTime _nowUtc;
    private readonly TimeSpan _lockPeriod;

    public UsernameCanOnlyBeChangedOncePerLockPeriod(DateTime? lastChangedAtUtc, DateTime nowUtc, TimeSpan lockPeriod)
    {
        _lastChangedAtUtc = lastChangedAtUtc;
        _nowUtc = nowUtc;
        _lockPeriod = lockPeriod;
    }

    public ErrorOr<Success> Check()
    {
        return _lastChangedAtUtc is { } lastChangedAtUtc && _nowUtc < lastChangedAtUtc + _lockPeriod
            ? Error.Validation("User.UsernameChangedTooRecently", "The username was changed too recently to be changed again yet.")
            : Result.Success;
    }
}
