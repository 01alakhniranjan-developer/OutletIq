using OutletIQ.Application.Features.Reports;

namespace OutletIQ.UnitTests.Application;

public class ReportServiceTests
{
    [Fact]
    public void Weekly_comparison_matches_each_day_with_the_same_weekday_last_week()
    {
        var today = new DateOnly(2026, 12, 20); // a Sunday
        var daily = new List<DailySalesDto>
        {
            new(today, 300m),               // this week, Sunday
            new(today.AddDays(-7), 200m),   // last week, Sunday
            new(today.AddDays(-6), 100m),   // this week, Monday
            new(today.AddDays(-30), 999m)   // outside both weeks: ignored
        };

        var result = ReportService.BuildWeeklyComparison(daily, today);

        Assert.Equal(7, result.Days.Count);
        Assert.Equal("Mon", result.Days[0].DayName);
        Assert.Equal("Sun", result.Days[6].DayName);
        Assert.Equal(300m, result.Days[6].ThisWeek);
        Assert.Equal(200m, result.Days[6].LastWeek);
        Assert.Equal(400m, result.ThisWeekTotal);
        Assert.Equal(200m, result.LastWeekTotal);
        Assert.Equal(100m, result.ChangePercent);
    }

    [Fact]
    public void Weekly_comparison_with_no_sales_last_week_does_not_divide_by_zero()
    {
        var today = new DateOnly(2026, 12, 20);
        Assert.Equal(0m, ReportService.BuildWeeklyComparison([], today).ChangePercent);
        Assert.Equal(100m, ReportService.BuildWeeklyComparison([new(today, 50m)], today).ChangePercent);
    }

    [Fact]
    public void Cache_key_ignores_outlet_order_but_changes_with_scope()
    {
        Guid a = Guid.NewGuid(), b = Guid.NewGuid();
        var from = new DateOnly(2026, 12, 14);
        var to = new DateOnly(2026, 12, 20);

        Assert.Equal(ReportService.Key("summary", [a, b], from, to), ReportService.Key("summary", [b, a], from, to));
        Assert.NotEqual(ReportService.Key("summary", [a], from, to), ReportService.Key("summary", [a, b], from, to));
        Assert.NotEqual(ReportService.Key("summary", [a], from, to), ReportService.Key("top-items:5", [a], from, to));
    }
}
