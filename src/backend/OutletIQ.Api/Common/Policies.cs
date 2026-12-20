using Microsoft.AspNetCore.Authorization;
using OutletIQ.Domain.Enums;

namespace OutletIQ.Api.Common;

/// <summary>
/// Named authorization policies. Controllers use [Authorize(Policy = ...)] so the role lists live in one place.
/// Outlet-level checks ("is this outlet yours?") happen in the application layer via IOutletScope.
/// </summary>
public static class Policies
{
    public const string ManagerOrAbove = nameof(ManagerOrAbove);
    public const string AreaManagerOrAdmin = nameof(AreaManagerOrAdmin);
    public const string AdminOnly = nameof(AdminOnly);

    public static void Configure(AuthorizationOptions options)
    {
        options.AddPolicy(ManagerOrAbove, p => p.RequireRole(
            nameof(Role.OutletManager), nameof(Role.AreaManager), nameof(Role.Admin)));
        options.AddPolicy(AreaManagerOrAdmin, p => p.RequireRole(nameof(Role.AreaManager), nameof(Role.Admin)));
        options.AddPolicy(AdminOnly, p => p.RequireRole(nameof(Role.Admin)));

        // Secure by default: every endpoint needs a signed-in user unless it says [AllowAnonymous].
        options.FallbackPolicy = new AuthorizationPolicyBuilder().RequireAuthenticatedUser().Build();
    }
}
