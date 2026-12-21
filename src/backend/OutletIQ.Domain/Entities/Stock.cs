namespace OutletIQ.Domain.Entities;

/// <summary>
/// Current quantity of one item at one outlet.
/// Quantity changes are done with atomic SQL updates (quantity = quantity - x) in the
/// infrastructure layer, so two cashiers selling at the same time never lose an update.
/// Quantity may go negative: an offline sale has already happened physically,
/// so the system records it and the negative number itself becomes an alert.
/// </summary>
public class Stock
{
    private Stock() { }

    public Stock(Guid outletId, Guid itemId, decimal quantity, decimal reorderLevel)
    {
        OutletId = outletId;
        ItemId = itemId;
        Quantity = quantity;
        ReorderLevel = reorderLevel;
    }

    public Guid OutletId { get; private set; }
    public Guid ItemId { get; private set; }
    public Item? Item { get; private set; }
    public Outlet? Outlet { get; private set; }
    public decimal Quantity { get; private set; }
    public decimal ReorderLevel { get; private set; }

    public bool IsLow => Quantity <= ReorderLevel;

    public void SetReorderLevel(decimal level)
    {
        if (level < 0) throw new Common.DomainException("Reorder level cannot be negative.");
        ReorderLevel = level;
    }
}
