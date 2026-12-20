namespace OutletIQ.Application.Features.Reports;

/// <summary>
/// Read-side queries for head-office reports. Implemented with Dapper and hand-written SQL in
/// Infrastructure: aggregations over many bills are simpler and faster in SQL than through
/// EF Core change-tracking entities (a small CQRS split: EF Core for writes, Dapper for reads).
/// </summary>
public interface IReportQueries
{
    Task<SalesSummaryDto> GetSalesSummaryAsync(IReadOnlyList<Guid> outletIds, DateOnly from, DateOnly to, CancellationToken ct);
    Task<IReadOnlyList<TopOutletDto>> GetTopOutletsAsync(IReadOnlyList<Guid> outletIds, DateOnly from, DateOnly to, int top, CancellationToken ct);
    Task<IReadOnlyList<TopItemDto>> GetTopItemsAsync(IReadOnlyList<Guid> outletIds, DateOnly from, DateOnly to, int top, CancellationToken ct);
    Task<IReadOnlyList<DailySalesDto>> GetDailySalesAsync(IReadOnlyList<Guid> outletIds, DateOnly from, DateOnly to, CancellationToken ct);
}
