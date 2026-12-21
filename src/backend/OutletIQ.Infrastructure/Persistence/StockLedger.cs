using Microsoft.EntityFrameworkCore;
using OutletIQ.Application.Common.Interfaces;

namespace OutletIQ.Infrastructure.Persistence;

/// <summary>
/// Atomic stock updates with PostgreSQL's INSERT ... ON CONFLICT DO UPDATE ("upsert").
/// The database adds the delta to the current value inside one statement, so concurrent
/// sales of the same item cannot overwrite each other (no read-modify-write race).
/// ExecuteSql runs on the DbContext's connection, so it joins the caller's open transaction.
/// </summary>
internal sealed class StockLedger(AppDbContext db) : IStockLedger
{
    public async Task ApplyAsync(IEnumerable<StockChange> changes, CancellationToken ct)
    {
        // Lock rows in a stable order (by item id) so two transactions touching the same
        // items always lock them in the same order and cannot deadlock each other.
        foreach (var change in changes.OrderBy(c => c.OutletId).ThenBy(c => c.ItemId))
        {
            await db.Database.ExecuteSqlInterpolatedAsync($"""
                INSERT INTO stocks (outlet_id, item_id, quantity, reorder_level)
                VALUES ({change.OutletId}, {change.ItemId}, {change.Quantity}, 0)
                ON CONFLICT (outlet_id, item_id)
                DO UPDATE SET quantity = stocks.quantity + EXCLUDED.quantity
                """, ct);
        }
    }
}
