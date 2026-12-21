using System.Globalization;
using System.Security.Cryptography;
using System.Text;
using Microsoft.Extensions.Caching.Distributed;
using Microsoft.Extensions.Options;
using OutletIQ.Application.Common;
using OutletIQ.Application.Common.Caching;
using OutletIQ.Application.Common.Security;
using OutletIQ.Domain.Common;

namespace OutletIQ.Application.Features.Reports;

public sealed class ReportCacheOptions
{
    public const string SectionName = "ReportCache";

    /// <summary>TTL when the range includes today: data still changes, so keep it short.</summary>
    public int TodaySeconds { get; set; } = 60;

    /// <summary>TTL for ranges fully in the past (only late offline bills can still change them).</summary>
    public int HistorySeconds { get; set; } = 600;
}

public interface IReportService
{
    Task<SalesSummaryDto> GetSalesSummaryAsync(ReportQuery query, CancellationToken ct);
    Task<IReadOnlyList<TopOutletDto>> GetTopOutletsAsync(ReportQuery query, CancellationToken ct);
    Task<IReadOnlyList<TopItemDto>> GetTopItemsAsync(ReportQuery query, CancellationToken ct);
    Task<WeeklyComparisonDto> GetWeeklyComparisonAsync(Guid? outletId, CancellationToken ct);
}

/// <summary>
/// Head-office reports with cache-aside caching in Redis.
/// The cache key contains the report name, the parameters and a hash of the caller's outlet scope,
/// so two users with different outlets never see each other's cached numbers.
/// </summary>
internal sealed class ReportService(
    IReportQueries queries,
    IOutletScope scope,
    IDistributedCache cache,
    IBusinessClock businessClock,
    IOptions<ReportCacheOptions> cacheOptions) : IReportService
{
    private const int DefaultTop = 5;

    public async Task<SalesSummaryDto> GetSalesSummaryAsync(ReportQuery query, CancellationToken ct)
    {
        var (outletIds, from, to) = await ResolveAsync(query, ct);
        return await cache.GetOrCreateAsync(Key("summary", outletIds, from, to),
            c => queries.GetSalesSummaryAsync(outletIds, from, to, c), Ttl(to), ct);
    }

    public async Task<IReadOnlyList<TopOutletDto>> GetTopOutletsAsync(ReportQuery query, CancellationToken ct)
    {
        var (outletIds, from, to) = await ResolveAsync(query, ct);
        var top = query.Top ?? DefaultTop;
        return await cache.GetOrCreateAsync(Key($"top-outlets:{top}", outletIds, from, to),
            c => queries.GetTopOutletsAsync(outletIds, from, to, top, c), Ttl(to), ct);
    }

    public async Task<IReadOnlyList<TopItemDto>> GetTopItemsAsync(ReportQuery query, CancellationToken ct)
    {
        var (outletIds, from, to) = await ResolveAsync(query, ct);
        var top = query.Top ?? DefaultTop;
        return await cache.GetOrCreateAsync(Key($"top-items:{top}", outletIds, from, to),
            c => queries.GetTopItemsAsync(outletIds, from, to, top, c), Ttl(to), ct);
    }

    /// <summary>The last 7 days (ending today) compared day by day with the 7 days before them.</summary>
    public async Task<WeeklyComparisonDto> GetWeeklyComparisonAsync(Guid? outletId, CancellationToken ct)
    {
        var outletIds = await scope.ResolveAsync(outletId, ct);
        var today = businessClock.Today;
        var from = today.AddDays(-13);

        var daily = await cache.GetOrCreateAsync(Key("daily", outletIds, from, today),
            c => queries.GetDailySalesAsync(outletIds, from, today, c), Ttl(today), ct);

        return BuildWeeklyComparison(daily, today);
    }

    /// <summary>Pure function (no I/O) so it is easy to unit test.</summary>
    internal static WeeklyComparisonDto BuildWeeklyComparison(IReadOnlyList<DailySalesDto> daily, DateOnly today)
    {
        var byDate = daily.ToDictionary(d => d.BusinessDate, d => d.TotalSales);
        decimal On(DateOnly date) => byDate.GetValueOrDefault(date);

        var days = Enumerable.Range(0, 7)
            .Select(i => today.AddDays(i - 6))
            .Select(d => new DayComparisonDto(
                d.ToString("ddd", CultureInfo.InvariantCulture), On(d), On(d.AddDays(-7))))
            .ToList();

        var thisWeek = days.Sum(d => d.ThisWeek);
        var lastWeek = days.Sum(d => d.LastWeek);
        var change = lastWeek == 0 ? (thisWeek == 0 ? 0 : 100) : Money.Round((thisWeek - lastWeek) / lastWeek * 100);
        return new WeeklyComparisonDto(days, thisWeek, lastWeek, change);
    }

    private async Task<(IReadOnlyList<Guid> OutletIds, DateOnly From, DateOnly To)> ResolveAsync(ReportQuery query, CancellationToken ct)
    {
        var outletIds = await scope.ResolveAsync(query.OutletId, ct);
        var to = query.To ?? businessClock.Today;
        var from = query.From ?? to.AddDays(-6);
        return (outletIds, from, to);
    }

    private TimeSpan Ttl(DateOnly to) => TimeSpan.FromSeconds(
        to >= businessClock.Today ? cacheOptions.Value.TodaySeconds : cacheOptions.Value.HistorySeconds);

    internal static string Key(string report, IReadOnlyList<Guid> outletIds, DateOnly from, DateOnly to)
    {
        // Redis adds the "outletiq:" instance prefix. Sort so the same set of outlets always gives the same key, then hash to keep keys short.
        var scopeText = string.Join(',', outletIds.OrderBy(g => g));
        var hash = Convert.ToHexString(SHA256.HashData(Encoding.UTF8.GetBytes(scopeText)))[..16];
        return $"reports:{report}:{from:yyyyMMdd}-{to:yyyyMMdd}:{hash}";
    }
}
