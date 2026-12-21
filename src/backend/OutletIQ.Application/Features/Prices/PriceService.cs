using Microsoft.EntityFrameworkCore;
using OutletIQ.Application.Common.Exceptions;
using OutletIQ.Application.Common.Interfaces;
using OutletIQ.Application.Common.Security;
using OutletIQ.Domain.Entities;

namespace OutletIQ.Application.Features.Prices;

public interface IPriceService
{
    Task<IReadOnlyList<OutletPriceDto>> GetAsync(Guid outletId, CancellationToken ct);
    Task SetAsync(Guid outletId, SetPricesRequest request, CancellationToken ct);
}

internal sealed class PriceService(IAppDbContext db, IOutletScope scope, IAuditWriter audit, TimeProvider clock)
    : IPriceService
{
    public async Task<IReadOnlyList<OutletPriceDto>> GetAsync(Guid outletId, CancellationToken ct)
    {
        await scope.EnsureAccessAsync(outletId, ct);
        return await db.OutletItemPrices.AsNoTracking()
            .Where(p => p.OutletId == outletId)
            .OrderBy(p => p.Item!.Name)
            .Select(p => new OutletPriceDto(p.ItemId, p.Item!.Sku, p.Item.Name, p.Price))
            .ToListAsync(ct);
    }

    /// <summary>Upserts prices for many items at once and records old → new values in the audit log.</summary>
    public async Task SetAsync(Guid outletId, SetPricesRequest request, CancellationToken ct)
    {
        await scope.EnsureAccessAsync(outletId, ct);

        var itemIds = request.Prices.Select(p => p.ItemId).ToList();
        var knownItems = await db.Items.Where(i => itemIds.Contains(i.Id)).Select(i => i.Id).ToListAsync(ct);
        var unknown = itemIds.Except(knownItems).FirstOrDefault();
        if (unknown != Guid.Empty) throw new NotFoundException(nameof(Item), unknown);

        var existing = await db.OutletItemPrices
            .Where(p => p.OutletId == outletId && itemIds.Contains(p.ItemId))
            .ToDictionaryAsync(p => p.ItemId, ct);

        var now = clock.GetUtcNow();
        var changes = new List<object>();
        foreach (var entry in request.Prices)
        {
            if (existing.TryGetValue(entry.ItemId, out var price))
            {
                if (price.Price == entry.Price) continue;
                changes.Add(new { entry.ItemId, oldPrice = price.Price, newPrice = entry.Price });
                price.SetPrice(entry.Price, now);
            }
            else
            {
                changes.Add(new { entry.ItemId, oldPrice = (decimal?)null, newPrice = entry.Price });
                db.OutletItemPrices.Add(new OutletItemPrice(outletId, entry.ItemId, entry.Price, now));
            }
        }

        if (changes.Count == 0) return;
        audit.Write(nameof(OutletItemPrice), outletId, "PricesChanged", changes);
        await db.SaveChangesAsync(ct);
    }
}
