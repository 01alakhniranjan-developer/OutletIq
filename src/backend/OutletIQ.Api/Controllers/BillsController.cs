using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using OutletIQ.Api.Common;
using OutletIQ.Application.Common.Models;
using OutletIQ.Application.Features.Bills;
using OutletIQ.Application.Features.Pos;

namespace OutletIQ.Api.Controllers;

[ApiController]
[Route("api")]
public sealed class BillsController(IPosService pos, IBillSyncService sync, IBillService bills) : ControllerBase
{
    /// <summary>Items, prices and stock for one outlet. The POS caches this to keep billing offline.</summary>
    [HttpGet("pos/catalog")]
    public Task<IReadOnlyList<CatalogItemDto>> Catalog([FromQuery] Guid outletId, CancellationToken ct) =>
        pos.GetCatalogAsync(outletId, ct);

    /// <summary>
    /// Idempotent upload of bills created on a POS device. Safe to retry: a bill that was
    /// already saved comes back as Duplicate. Always 200 with a result per bill.
    /// </summary>
    [HttpPost("sync/bills")]
    [RequestSizeLimit(2_000_000)]
    public Task<SyncBillsResponse> Sync(SyncBillsRequest request, CancellationToken ct) => sync.SyncAsync(request, ct);

    [HttpGet("bills")]
    public Task<PagedResult<BillSummaryDto>> Search([FromQuery] BillQuery query, CancellationToken ct) =>
        bills.SearchAsync(query, ct);

    [HttpGet("bills/{id:guid}")]
    public Task<BillDetailDto> Get(Guid id, CancellationToken ct) => bills.GetAsync(id, ct);

    [HttpPost("bills/{id:guid}/void")]
    [Authorize(Policy = Policies.ManagerOrAbove)]
    public Task<BillDetailDto> Void(Guid id, VoidBillRequest request, CancellationToken ct) => bills.VoidAsync(id, request, ct);
}
