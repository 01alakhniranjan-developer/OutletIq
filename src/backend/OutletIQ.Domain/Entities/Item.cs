using OutletIQ.Domain.Common;

namespace OutletIQ.Domain.Entities;

/// <summary>A product that can be sold. The price lives per outlet in <see cref="OutletItemPrice"/>.</summary>
public class Item : Entity
{
    private Item() { }

    public Item(string sku, string name, Guid categoryId, decimal gstRate, string unit)
    {
        EnsureValidGst(gstRate);
        Sku = sku.Trim().ToUpperInvariant();
        Name = name.Trim();
        CategoryId = categoryId;
        GstRate = gstRate;
        Unit = unit.Trim();
        IsActive = true;
    }

    public string Sku { get; private set; } = null!;
    public string Name { get; private set; } = null!;
    public Guid CategoryId { get; private set; }
    public Category? Category { get; private set; }

    /// <summary>GST percentage, e.g. 5 means 5%.</summary>
    public decimal GstRate { get; private set; }
    public string Unit { get; private set; } = null!;
    public bool IsActive { get; private set; }

    public void Update(string name, Guid categoryId, decimal gstRate, string unit, bool isActive)
    {
        EnsureValidGst(gstRate);
        Name = name.Trim();
        CategoryId = categoryId;
        GstRate = gstRate;
        Unit = unit.Trim();
        IsActive = isActive;
    }

    private static void EnsureValidGst(decimal gstRate)
    {
        if (!GstRates.IsValid(gstRate))
            throw new DomainException($"GST rate {gstRate}% is not an allowed slab.");
    }
}
