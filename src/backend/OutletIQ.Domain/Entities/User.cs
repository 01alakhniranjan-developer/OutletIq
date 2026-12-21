using OutletIQ.Domain.Common;
using OutletIQ.Domain.Enums;

namespace OutletIQ.Domain.Entities;

public class User : Entity
{
    private readonly List<UserOutlet> _outlets = [];

    private User() { }

    public User(string userName, string fullName, Role role)
    {
        UserName = userName.Trim().ToLowerInvariant();
        FullName = fullName.Trim();
        Role = role;
        IsActive = true;
    }

    public string UserName { get; private set; } = null!;
    public string FullName { get; private set; } = null!;
    public string PasswordHash { get; private set; } = string.Empty;
    public Role Role { get; private set; }
    public bool IsActive { get; private set; }

    /// <summary>Outlets this user is assigned to. Admins see every outlet regardless.</summary>
    public IReadOnlyCollection<UserOutlet> Outlets => _outlets.AsReadOnly();

    public void SetPasswordHash(string hash) => PasswordHash = hash;

    public void AssignOutlets(IEnumerable<Guid> outletIds)
    {
        _outlets.Clear();
        foreach (var id in outletIds.Distinct())
            _outlets.Add(new UserOutlet(Id, id));
    }
}

public class UserOutlet
{
    private UserOutlet() { }

    public UserOutlet(Guid userId, Guid outletId)
    {
        UserId = userId;
        OutletId = outletId;
    }

    public Guid UserId { get; private set; }
    public Guid OutletId { get; private set; }
    public Outlet? Outlet { get; private set; }
}
