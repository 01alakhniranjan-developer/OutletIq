using OutletIQ.Domain.Common;

namespace OutletIQ.Domain.Entities;

/// <summary>
/// Outlet-wise selling price of an item (excluding GST).
/// The same samosa can cost more at an airport outlet than at a railway station outlet.
/// </summary>
public class OutletItemPrice
{
    private OutletItemPrice() { }

    public OutletItemPrice(Guid outletId, Guid itemId, decimal price, DateTimeOffset now)
    {
        OutletId = outletId;
        ItemId = itemId;
        SetPrice(price, now);
    }

    public Guid OutletId { get; private set; }
    public Guid ItemId { get; private set; }
    public Item? Item { get; private set; }
    public decimal Price { get; private set; }
    public DateTimeOffset UpdatedAt { get; private set; }

    public void SetPrice(decimal price, DateTimeOffset now)
    {
        if (price < 0) throw new DomainException("Price cannot be negative.");
        Price = Money.Round(price);
        UpdatedAt = now;
    }
}
