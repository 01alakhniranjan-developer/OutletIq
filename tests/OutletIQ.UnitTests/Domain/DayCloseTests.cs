using OutletIQ.Domain.Common;
using OutletIQ.Domain.Entities;
using OutletIQ.Domain.Enums;

namespace OutletIQ.UnitTests.Domain;

public class DayCloseTests
{
    private static DayClose Close(decimal expected, decimal counted, decimal tolerance = 1m) =>
        DayClose.Create(Guid.NewGuid(), new DateOnly(2026, 12, 19), 10, 2500m, expected, counted, tolerance,
            null, Guid.NewGuid(), DateTimeOffset.UtcNow);

    [Fact]
    public void Exact_cash_is_balanced()
    {
        var close = Close(1000m, 1000m);
        Assert.Equal(DayCloseStatus.Balanced, close.Status);
        Assert.Equal(0m, close.Difference);
    }

    [Fact]
    public void Difference_within_tolerance_is_balanced() =>
        Assert.Equal(DayCloseStatus.Balanced, Close(1000m, 999.50m).Status);

    [Fact]
    public void Shortage_beyond_tolerance_is_a_mismatch_with_negative_difference()
    {
        var close = Close(1000m, 950m);
        Assert.Equal(DayCloseStatus.Mismatch, close.Status);
        Assert.Equal(-50m, close.Difference);
    }

    [Fact]
    public void Excess_cash_is_also_a_mismatch() =>
        Assert.Equal(DayCloseStatus.Mismatch, Close(1000m, 1020m).Status);

    [Fact]
    public void Negative_counted_cash_is_rejected() =>
        Assert.Throws<DomainException>(() => Close(1000m, -1m));
}
