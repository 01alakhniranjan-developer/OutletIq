using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using OutletIQ.Api.Common;
using OutletIQ.Application.Common.Models;
using OutletIQ.Application.Features.Stock;

namespace OutletIQ.Api.Controllers;

[ApiController]
[Route("api/stock")]
public sealed class StockController(IStockService stock) : ControllerBase
{
    [HttpGet]
    public Task<IReadOnlyList<StockDto>> Get([FromQuery] Guid outletId, CancellationToken ct) => stock.GetAsync(outletId, ct);

    [HttpGet("low")]
    public Task<IReadOnlyList<StockDto>> Low(CancellationToken ct) => stock.GetLowStockAsync(ct);

    [HttpPost("in")]
    [Authorize(Policy = Policies.ManagerOrAbove)]
    public async Task<IActionResult> StockIn(StockInRequest request, CancellationToken ct)
    {
        await stock.StockInAsync(request, ct);
        return NoContent();
    }

    [HttpPut("reorder-level")]
    [Authorize(Policy = Policies.ManagerOrAbove)]
    public async Task<IActionResult> SetReorderLevel(SetReorderLevelRequest request, CancellationToken ct)
    {
        await stock.SetReorderLevelAsync(request, ct);
        return NoContent();
    }

    [HttpGet("movements")]
    public Task<PagedResult<StockMovementDto>> Movements([FromQuery] StockMovementQuery query, CancellationToken ct) =>
        stock.GetMovementsAsync(query, ct);
}
