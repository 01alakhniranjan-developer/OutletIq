using OutletIQ.Domain.Enums;

namespace OutletIQ.Application.Common.Interfaces;

/// <summary>The signed-in user, read from the JWT claims of the current request.</summary>
public interface ICurrentUser
{
    bool IsAuthenticated { get; }
    Guid UserId { get; }
    string UserName { get; }
    Role Role { get; }

    /// <summary>Outlet ids assigned to the user (empty for Admin, who can see every outlet).</summary>
    IReadOnlyList<Guid> AssignedOutletIds { get; }
}
