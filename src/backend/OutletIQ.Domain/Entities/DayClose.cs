using OutletIQ.Domain.Common;
using OutletIQ.Domain.Enums;

namespace OutletIQ.Domain.Entities;

/// <summary>
/// End-of-day closing for one outlet and one business date.
/// The manager counts the cash drawer; the system compares it with cash sales.
/// </summary>
public class DayClose : Entity
{
    private DayClose() { }

    public static DayClose Create(
        Guid outletId,
        DateOnly businessDate,
        int billCount,
        decimal totalSales,
        decimal expectedCash,
        decimal countedCash,
        decimal tolerance,
        string? notes,
        Guid closedBy,
        DateTimeOffset closedAt)
    {
        if (countedCash < 0) throw new DomainException("Counted cash cannot be negative.");

        var difference = Money.Round(countedCash - expectedCash);
        return new DayClose
        {
            OutletId = outletId,
            BusinessDate = businessDate,
            BillCount = billCount,
            TotalSales = Money.Round(totalSales),
            ExpectedCash = Money.Round(expectedCash),
            CountedCash = Money.Round(countedCash),
            Difference = difference,
            // A small tolerance (e.g. one rupee) avoids flagging coin-rounding differences.
            Status = Math.Abs(difference) <= tolerance ? DayCloseStatus.Balanced : DayCloseStatus.Mismatch,
            Notes = string.IsNullOrWhiteSpace(notes) ? null : notes.Trim(),
            ClosedBy = closedBy,
            ClosedAt = closedAt
        };
    }

    public Guid OutletId { get; private set; }
    public Outlet? Outlet { get; private set; }
    public DateOnly BusinessDate { get; private set; }
    public int BillCount { get; private set; }
    public decimal TotalSales { get; private set; }
    public decimal ExpectedCash { get; private set; }
    public decimal CountedCash { get; private set; }

    /// <summary>Counted minus expected. Negative means cash is short.</summary>
    public decimal Difference { get; private set; }
    public DayCloseStatus Status { get; private set; }
    public string? Notes { get; private set; }
    public Guid ClosedBy { get; private set; }
    public User? ClosedByUser { get; private set; }
    public DateTimeOffset ClosedAt { get; private set; }
}
