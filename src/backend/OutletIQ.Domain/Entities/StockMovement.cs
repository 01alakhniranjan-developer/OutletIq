using OutletIQ.Domain.Common;
using OutletIQ.Domain.Enums;

namespace OutletIQ.Domain.Entities;

/// <summary>
/// Append-only ledger of every stock change. Current stock can always be rebuilt
/// by summing movements, which makes stock disputes easy to investigate.
/// </summary>
public class StockMovement : Entity
{
    private StockMovement() { }

    public StockMovement(Guid outletId, Guid itemId, decimal quantity, StockMovementType type,
        string reference, Guid? createdBy, DateTimeOffset createdAt)
    {
        OutletId = outletId;
        ItemId = itemId;
        Quantity = quantity;
        Type = type;
        Reference = reference;
        CreatedBy = createdBy;
        CreatedAt = createdAt;
    }

    public Guid OutletId { get; private set; }
    public Guid ItemId { get; private set; }
    public Item? Item { get; private set; }

    /// <summary>Signed quantity: positive adds stock, negative removes it.</summary>
    public decimal Quantity { get; private set; }
    public StockMovementType Type { get; private set; }
    public string Reference { get; private set; } = null!;
    public Guid? CreatedBy { get; private set; }
    public User? CreatedByUser { get; private set; }
    public DateTimeOffset CreatedAt { get; private set; }
}
