namespace OutletIQ.Application.Common.Interfaces;

/// <summary>A change to one item's stock at one outlet. Positive adds, negative removes.</summary>
public sealed record StockChange(Guid OutletId, Guid ItemId, decimal Quantity);

/// <summary>
/// Applies stock changes with a single atomic SQL statement per row
/// ("quantity = quantity + @delta", inserting the row if it does not exist yet).
/// Doing it in SQL instead of read-modify-write in C# avoids lost updates when
/// two bills for the same item are saved at the same moment.
/// Runs inside the caller's current transaction.
/// </summary>
public interface IStockLedger
{
    Task ApplyAsync(IEnumerable<StockChange> changes, CancellationToken ct);
}
