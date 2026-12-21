using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using OutletIQ.Api.Common;
using OutletIQ.Application.Features.Catalog;
using OutletIQ.Application.Features.Outlets;
using OutletIQ.Application.Features.Prices;

namespace OutletIQ.Api.Controllers;

[ApiController]
[Route("api")]
public sealed class MasterDataController(IOutletService outlets, ICatalogService catalog, IPriceService prices) : ControllerBase
{
    [HttpGet("outlets")]
    public Task<IReadOnlyList<OutletDto>> GetOutlets(CancellationToken ct) => outlets.GetAllAsync(ct);

    [HttpPost("outlets")]
    [Authorize(Policy = Policies.AdminOnly)]
    public async Task<ActionResult<OutletDto>> CreateOutlet(CreateOutletRequest request, CancellationToken ct) =>
        StatusCode(StatusCodes.Status201Created, await outlets.CreateAsync(request, ct));

    [HttpPut("outlets/{id:guid}")]
    [Authorize(Policy = Policies.AdminOnly)]
    public Task<OutletDto> UpdateOutlet(Guid id, UpdateOutletRequest request, CancellationToken ct) =>
        outlets.UpdateAsync(id, request, ct);

    [HttpGet("categories")]
    public Task<IReadOnlyList<CategoryDto>> GetCategories(CancellationToken ct) => catalog.GetCategoriesAsync(ct);

    [HttpPost("categories")]
    [Authorize(Policy = Policies.AdminOnly)]
    public async Task<ActionResult<CategoryDto>> CreateCategory(CreateCategoryRequest request, CancellationToken ct) =>
        StatusCode(StatusCodes.Status201Created, await catalog.CreateCategoryAsync(request, ct));

    [HttpGet("items")]
    public Task<IReadOnlyList<ItemDto>> GetItems(CancellationToken ct) => catalog.GetItemsAsync(ct);

    [HttpPost("items")]
    [Authorize(Policy = Policies.AdminOnly)]
    public async Task<ActionResult<ItemDto>> CreateItem(CreateItemRequest request, CancellationToken ct) =>
        StatusCode(StatusCodes.Status201Created, await catalog.CreateItemAsync(request, ct));

    [HttpPut("items/{id:guid}")]
    [Authorize(Policy = Policies.AdminOnly)]
    public Task<ItemDto> UpdateItem(Guid id, UpdateItemRequest request, CancellationToken ct) =>
        catalog.UpdateItemAsync(id, request, ct);

    [HttpGet("outlets/{outletId:guid}/prices")]
    public Task<IReadOnlyList<OutletPriceDto>> GetPrices(Guid outletId, CancellationToken ct) => prices.GetAsync(outletId, ct);

    [HttpPut("outlets/{outletId:guid}/prices")]
    [Authorize(Policy = Policies.AreaManagerOrAdmin)]
    public async Task<IActionResult> SetPrices(Guid outletId, SetPricesRequest request, CancellationToken ct)
    {
        await prices.SetAsync(outletId, request, ct);
        return NoContent();
    }
}
