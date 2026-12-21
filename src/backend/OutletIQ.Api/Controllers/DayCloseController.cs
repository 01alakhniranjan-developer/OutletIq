using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using OutletIQ.Api.Common;
using OutletIQ.Application.Features.DayClose;

namespace OutletIQ.Api.Controllers;

[ApiController]
[Route("api/day-close")]
public sealed class DayCloseController(IDayCloseService dayClose) : ControllerBase
{
    [HttpGet("preview")]
    public Task<DayClosePreviewDto> Preview([FromQuery] Guid outletId, [FromQuery] DateOnly businessDate, CancellationToken ct) =>
        dayClose.PreviewAsync(outletId, businessDate, ct);

    [HttpPost]
    [Authorize(Policy = Policies.ManagerOrAbove)]
    public async Task<ActionResult<DayCloseDto>> Close(CloseDayRequest request, CancellationToken ct) =>
        StatusCode(StatusCodes.Status201Created, await dayClose.CloseAsync(request, ct));

    [HttpGet]
    public Task<IReadOnlyList<DayCloseDto>> List([FromQuery] DayCloseQuery query, CancellationToken ct) =>
        dayClose.ListAsync(query, ct);
}
