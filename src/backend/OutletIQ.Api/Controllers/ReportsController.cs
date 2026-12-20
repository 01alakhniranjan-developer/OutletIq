using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using OutletIQ.Api.Common;
using OutletIQ.Application.Features.Reports;

namespace OutletIQ.Api.Controllers;

[ApiController]
[Route("api/reports")]
[Authorize(Policy = Policies.ManagerOrAbove)]
public sealed class ReportsController(IReportService reports) : ControllerBase
{
    [HttpGet("sales-summary")]
    public Task<SalesSummaryDto> SalesSummary([FromQuery] ReportQuery query, CancellationToken ct) =>
        reports.GetSalesSummaryAsync(query, ct);

    [HttpGet("top-outlets")]
    public Task<IReadOnlyList<TopOutletDto>> TopOutlets([FromQuery] ReportQuery query, CancellationToken ct) =>
        reports.GetTopOutletsAsync(query, ct);

    [HttpGet("top-items")]
    public Task<IReadOnlyList<TopItemDto>> TopItems([FromQuery] ReportQuery query, CancellationToken ct) =>
        reports.GetTopItemsAsync(query, ct);

    [HttpGet("weekly-comparison")]
    public Task<WeeklyComparisonDto> WeeklyComparison([FromQuery] Guid? outletId, CancellationToken ct) =>
        reports.GetWeeklyComparisonAsync(outletId, ct);
}
