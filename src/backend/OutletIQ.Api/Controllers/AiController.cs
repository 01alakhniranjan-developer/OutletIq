using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.RateLimiting;
using OutletIQ.Api.Common;
using OutletIQ.Application.Features.Ai;

namespace OutletIQ.Api.Controllers;

[ApiController]
[Route("api/ai")]
[Authorize(Policy = Policies.ManagerOrAbove)]
public sealed class AiController(IAiAssistantService assistant) : ControllerBase
{
    /// <summary>Answers a business question in plain language, with the SQL used, the rows and a chart hint.</summary>
    [HttpPost("ask")]
    [EnableRateLimiting("ai")] // each question can cost money with a real model
    public Task<AiAnswerDto> Ask(AskRequest request, CancellationToken ct) => assistant.AskAsync(request, ct);
}
