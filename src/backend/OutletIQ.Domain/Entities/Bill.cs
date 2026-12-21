using OutletIQ.Domain.Common;
using OutletIQ.Domain.Enums;

namespace OutletIQ.Domain.Entities;

/// <summary>
/// A sale. The bill is the aggregate root: its lines are only created through it,
/// and its totals are always calculated here, never trusted from the client.
/// </summary>
public class Bill : Entity
{
    private readonly List<BillLine> _lines = [];

    private Bill() { }

    /// <summary>
    /// Creates a completed bill. <paramref name="id"/> comes from the POS device:
    /// it is the idempotency key that lets the device retry a sync safely.
    /// </summary>
    public static Bill Create(
        Guid id,
        Guid outletId,
        string billNumber,
        DateOnly businessDate,
        DateTimeOffset billedAt,
        PaymentMode paymentMode,
        Guid cashierId,
        string deviceId,
        IEnumerable<BillLineInput> lines,
        DateTimeOffset syncedAt)
    {
        if (id == Guid.Empty) throw new DomainException("Bill id is required.");
        if (string.IsNullOrWhiteSpace(billNumber)) throw new DomainException("Bill number is required.");

        var bill = new Bill
        {
            Id = id,
            OutletId = outletId,
            BillNumber = billNumber.Trim().ToUpperInvariant(),
            BusinessDate = businessDate,
            BilledAt = billedAt.ToUniversalTime(), // PostgreSQL timestamptz stores UTC
            PaymentMode = paymentMode,
            CashierId = cashierId,
            DeviceId = deviceId,
            Status = BillStatus.Completed,
            SyncedAt = syncedAt.ToUniversalTime()
        };

        foreach (var input in lines)
            bill._lines.Add(BillLine.Create(bill.Id, input));

        if (bill._lines.Count == 0) throw new DomainException("A bill needs at least one line.");

        bill.SubTotal = Money.Round(bill._lines.Sum(l => l.TaxableAmount));
        bill.TaxTotal = Money.Round(bill._lines.Sum(l => l.TaxAmount));
        bill.GrandTotal = Money.Round(bill.SubTotal + bill.TaxTotal);
        return bill;
    }

    public Guid OutletId { get; private set; }
    public Outlet? Outlet { get; private set; }
    public string BillNumber { get; private set; } = null!;

    /// <summary>The trading day the sale belongs to (used for day close), not the server date.</summary>
    public DateOnly BusinessDate { get; private set; }

    /// <summary>When the sale happened at the counter (device clock).</summary>
    public DateTimeOffset BilledAt { get; private set; }

    /// <summary>When the server received the bill. Differs from BilledAt for offline bills.</summary>
    public DateTimeOffset SyncedAt { get; private set; }

    public PaymentMode PaymentMode { get; private set; }
    public BillStatus Status { get; private set; }
    public Guid CashierId { get; private set; }
    public User? Cashier { get; private set; }
    public string DeviceId { get; private set; } = null!;

    public decimal SubTotal { get; private set; }
    public decimal TaxTotal { get; private set; }
    public decimal GrandTotal { get; private set; }

    /// <summary>True when the bill arrived after its business day was already closed.</summary>
    public bool IsLateEntry { get; private set; }

    public DateTimeOffset? VoidedAt { get; private set; }
    public Guid? VoidedBy { get; private set; }
    public User? VoidedByUser { get; private set; }
    public string? VoidReason { get; private set; }

    public IReadOnlyCollection<BillLine> Lines => _lines.AsReadOnly();

    public void MarkAsLateEntry() => IsLateEntry = true;

    /// <summary>
    /// Cancels the bill. Nothing is deleted: the bill stays for audit with who/when/why.
    /// Stock reversal is done by the application service that calls this.
    /// </summary>
    public void Void(Guid userId, string reason, DateTimeOffset now)
    {
        if (Status == BillStatus.Voided) throw new DomainException("Bill is already voided.");
        if (string.IsNullOrWhiteSpace(reason)) throw new DomainException("A reason is required to void a bill.");

        Status = BillStatus.Voided;
        VoidedBy = userId;
        VoidedAt = now;
        VoidReason = reason.Trim();
    }
}

/// <summary>What the caller supplies for a line. Name and GST are snapshots taken at sale time.</summary>
public sealed record BillLineInput(Guid ItemId, string ItemName, decimal Quantity, decimal UnitPrice, decimal GstRate);

public class BillLine : Entity
{
    private BillLine() { }

    internal static BillLine Create(Guid billId, BillLineInput input)
    {
        if (input.Quantity <= 0) throw new DomainException("Quantity must be greater than zero.");
        if (input.UnitPrice < 0) throw new DomainException("Unit price cannot be negative.");
        if (!GstRates.IsValid(input.GstRate)) throw new DomainException($"GST rate {input.GstRate}% is not an allowed slab.");

        // GST is calculated and rounded per line, then summed. This matches what the
        // POS shows the customer line by line.
        var taxable = Money.Round(input.Quantity * input.UnitPrice);
        var tax = Money.Round(taxable * input.GstRate / 100m);

        return new BillLine
        {
            BillId = billId,
            ItemId = input.ItemId,
            ItemName = input.ItemName,
            Quantity = input.Quantity,
            UnitPrice = Money.Round(input.UnitPrice),
            GstRate = input.GstRate,
            TaxableAmount = taxable,
            TaxAmount = tax,
            LineTotal = Money.Round(taxable + tax)
        };
    }

    public Guid BillId { get; private set; }
    public Guid ItemId { get; private set; }
    public string ItemName { get; private set; } = null!;
    public decimal Quantity { get; private set; }
    public decimal UnitPrice { get; private set; }
    public decimal GstRate { get; private set; }
    public decimal TaxableAmount { get; private set; }
    public decimal TaxAmount { get; private set; }
    public decimal LineTotal { get; private set; }
}
