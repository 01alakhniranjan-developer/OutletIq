using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.RateLimiting;
using OutletIQ.Application.Features.Auth;

namespace OutletIQ.Api.Controllers;

[ApiController]
[Route("api/auth")]
public sealed class AuthController(IAuthService auth) : ControllerBase
{
    /// <summary>Signs in and returns a JWT plus the user's profile and outlets.</summary>
    [HttpPost("login")]
    [AllowAnonymous]
    [EnableRateLimiting("login")] // slows down password guessing
    public Task<LoginResponse> Login(LoginRequest request, CancellationToken ct) => auth.LoginAsync(request, ct);

    [HttpGet("me")]
    public Task<CurrentUserDto> Me(CancellationToken ct) => auth.GetCurrentUserAsync(ct);
}
