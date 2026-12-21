using OutletIQ.Application.Common.Interfaces;
using OutletIQ.Domain.Enums;
using OutletIQ.Infrastructure.Security;

namespace OutletIQ.Api.Common;

/// <summary>Reads the signed-in user from the validated JWT on the current request.</summary>
internal sealed class HttpCurrentUser(IHttpContextAccessor accessor) : ICurrentUser
{
    private System.Security.Claims.ClaimsPrincipal? Principal => accessor.HttpContext?.User;

    public bool IsAuthenticated => Principal?.Identity?.IsAuthenticated == true;

    public Guid UserId => Guid.TryParse(Principal?.FindFirst(OutletIqClaims.Subject)?.Value, out var id) ? id : Guid.Empty;

    public string UserName => Principal?.FindFirst(OutletIqClaims.UserName)?.Value ?? "anonymous";

    public Role Role => Enum.TryParse<Role>(Principal?.FindFirst(OutletIqClaims.Role)?.Value, out var role) ? role : Role.Cashier;

    public IReadOnlyList<Guid> AssignedOutletIds =>
        Principal?.FindAll(OutletIqClaims.Outlet)
            .Select(c => Guid.TryParse(c.Value, out var id) ? id : Guid.Empty)
            .Where(id => id != Guid.Empty)
            .ToList() ?? [];
}
