using System;

namespace Conduit.Identity.Application.UnitTests.TestDoubles;

internal sealed class StubTimeProvider(DateTimeOffset utcNow) : TimeProvider
{
    public DateTimeOffset UtcNow { get; set; } = utcNow;

    public override DateTimeOffset GetUtcNow() => UtcNow;
}
