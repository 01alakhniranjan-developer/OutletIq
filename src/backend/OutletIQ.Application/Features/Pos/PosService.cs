using Microsoft.EntityFrameworkCore;
using OutletIQ.Application.Common.Interfaces;
using OutletIQ.Application.Common.Security;

namespace OutletIQ.Application.Features.Pos;

public sealed record CatalogItemDto(Guid ItemId, string Sku, string Name, string CategoryName,
    decimal Price, decimal GstRate, string Unit, decimal StockQuantity);

public interface IPosService
{
    /// <summary>Everything the POS needs to bill offline: active items priced at this outlet, with current stock.</summary>
    Task<IReadOnlyList<CatalogItemDto>> GetCatalogAsync(Guid outletId, CancellationToken ct);
}

internal sealed class PosService(IAppDbContext db, IOutletScope scope) : IPosService
{
    public async Task<IReadOnlyList<CatalogItemDto>> GetCatalogAsync(Guid outletId, CancellationToken ct)
    {
        await scope.EnsureAccessAsync(outletId, ct);

        // Left join to stock: an item can be priced before its first stock-in.
        return await (
            from p in db.OutletItemPrices.AsNoTracking()
            where p.OutletId == outletId && p.Item!.IsActive
            join s in db.Stocks.AsNoTracking() on new { p.OutletId, p.ItemId } equals new { s.OutletId, s.ItemId } into stock
            from s in stock.DefaultIfEmpty()
            orderby p.Item!.Category!.Name, p.Item!.Name
            select new CatalogItemDto(p.ItemId, p.Item!.Sku, p.Item.Name, p.Item.Category!.Name,
                p.Price, p.Item.GstRate, p.Item.Unit, s == null ? 0 : s.Quantity)
        ).ToListAsync(ct);
    }
}
