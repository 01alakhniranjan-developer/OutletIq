using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using OutletIQ.Api.Common;
using OutletIQ.Application.Common.Models;
using OutletIQ.Application.Features.Audit;
using OutletIQ.Application.Features.Users;

namespace OutletIQ.Api.Controllers;

[ApiController]
[Route("api")]
public sealed class AdminController(IAuditService audit, IUserService users) : ControllerBase
{
    [HttpGet("audit")]
    [Authorize(Policy = Policies.AreaManagerOrAdmin)]
    public Task<PagedResult<AuditLogDto>> Audit([FromQuery] AuditQuery query, CancellationToken ct) => audit.SearchAsync(query, ct);

    [HttpGet("users")]
    [Authorize(Policy = Policies.AdminOnly)]
    public Task<IReadOnlyList<UserDto>> GetUsers(CancellationToken ct) => users.GetAllAsync(ct);

    [HttpPost("users")]
    [Authorize(Policy = Policies.AdminOnly)]
    public async Task<ActionResult<UserDto>> CreateUser(CreateUserRequest request, CancellationToken ct) =>
        StatusCode(StatusCodes.Status201Created, await users.CreateAsync(request, ct));
}
