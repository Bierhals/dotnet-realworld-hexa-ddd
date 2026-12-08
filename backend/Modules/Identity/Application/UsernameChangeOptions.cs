using System;

namespace Conduit.Identity.Application;

/// <summary>
/// How long a user has to wait between two renames, and how long a username given up by a rename
/// stays locked. Other modules learn about a rename only through an asynchronously delivered
/// integration event, so the period has to cover that delivery with plenty of room to spare.
/// </summary>
public sealed class UsernameChangeOptions
{
    public const string SectionName = "Identity:UsernameChange";

    public TimeSpan LockPeriod { get; set; } = TimeSpan.FromDays(1);
}
