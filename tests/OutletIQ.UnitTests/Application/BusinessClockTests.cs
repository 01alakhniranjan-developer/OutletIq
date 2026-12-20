using Microsoft.Extensions.Options;
using OutletIQ.Application.Common;

namespace OutletIQ.UnitTests.Application;

public class BusinessClockTests
{
    private sealed class FixedTimeProvider(DateTimeOffset now) : TimeProvider
    {
        public override DateTimeOffset GetUtcNow() => now;
    }

    [Fact]
    public void Today_follows_india_time_not_utc()
    {
        // 20 Dec 2026 at 20:00 UTC is already 21 Dec 01:30 in India.
        var clock = new BusinessClock(new FixedTimeProvider(new DateTimeOffset(2026, 12, 20, 20, 0, 0, TimeSpan.Zero)),
            Options.Create(new BusinessOptions { TimeZone = "Asia/Kolkata" }));

        Assert.Equal(new DateOnly(2026, 12, 21), clock.Today);
    }
}
