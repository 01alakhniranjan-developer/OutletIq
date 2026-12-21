using OutletIQ.Domain.Common;

namespace OutletIQ.Domain.Entities;

/// <summary>A physical store / counter. The short code (e.g. PAT01) prefixes every bill number.</summary>
public class Outlet : Entity
{
    private Outlet() { } // for EF Core

    public Outlet(string code, string name, string city, string area)
    {
        Code = NormalizeCode(code);
        Name = name.Trim();
        City = city.Trim();
        Area = area.Trim();
        IsActive = true;
    }

    public string Code { get; private set; } = null!;
    public string Name { get; private set; } = null!;
    public string City { get; private set; } = null!;
    public string Area { get; private set; } = null!;
    public bool IsActive { get; private set; }

    public void Update(string name, string city, string area, bool isActive)
    {
        Name = name.Trim();
        City = city.Trim();
        Area = area.Trim();
        IsActive = isActive;
    }

    public static string NormalizeCode(string code) => code.Trim().ToUpperInvariant();
}
