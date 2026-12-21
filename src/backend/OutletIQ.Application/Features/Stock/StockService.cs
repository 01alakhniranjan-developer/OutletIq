using Microsoft.EntityFrameworkCore;
using OutletIQ.Application.Common.Exceptions;
using OutletIQ.Application.Common.Interfaces;
using OutletIQ.Application.Common.Models;
using OutletIQ.Application.Common.Security;
using OutletIQ.Domain.Entities;
using OutletIQ.Domain.Enums;

namespace OutletIQ.Application.Features.Stock;

public interface IStockService
{
    Task<IReadOnlyList<StockDto>> GetAsync(Guid outletId, CancellationToken ct);
    Task<IReadOnlyList<StockDto>> GetLowStockAsync(CancellationToken ct);
    Task StockInAsync(StockInRequest request, CancellationToken ct);
    Task SetReorderLevelAsync(SetReorderLevelRequest request, CancellationToken ct);
    Task<PagedResult<StockMovementDto>> GetMovementsAsync(StockMovementQuery query, CancellationToken ct);
}

internal sealed class StockService(
    IAppDbContext db,
    IOutletScope scope,
    IStockLedger stockLedger,
    IAuditWriter audit,
    ICurrentUser currentUser,
    TimeProvider clock) : IStockService
{
    public async Task<IReadOnlyList<StockDto>> GetAsync(Guid outletId, CancellationToken ct)
    {
        await scope.EnsureAccessAsync(outletId, ct);
        // Order on entity columns before projecting: EF Core cannot translate ORDER BY on a DTO constructor.
        return await Project(db.Stocks.AsNoTracking().Where(s => s.OutletId == outletId).OrderBy(s => s.Item!.Name))
            .ToListAsync(ct);
    }

    /// <summary>Low-stock alerts: every row in the user's outlets at or below its reorder level.</summary>
    public async Task<IReadOnlyList<StockDto>> GetLowStockAsync(CancellationToken ct)
    {
        var outletIds = await scope.GetAccessibleOutletIdsAsync(ct);
        return await Project(db.Stocks.AsNoTracking()
                .Where(s => outletIds.Contains(s.OutletId) && s.Quantity <= s.ReorderLevel)
                .OrderBy(s => s.Quantity - s.ReorderLevel).ThenBy(s => s.Outlet!.Code))
            .ToListAsync(ct);
    }

    /// <summary>Goods received from head office / supplier. Adds stock and records a StockIn movement per line.</summary>
    public async Task StockInAsync(StockInRequest request, CancellationToken ct)
    {
        await scope.EnsureAccessAsync(request.OutletId, ct);

        var itemIds = request.Lines.Select(l => l.ItemId).Distinct().ToList();
        var found = await db.Items.CountAsync(i => itemIds.Contains(i.Id), ct);
        if (found != itemIds.Count) throw new NotFoundException(nameof(Item), "one or more items");

        var now = clock.GetUtcNow();
        await using var tx = await db.Database.BeginTransactionAsync(ct);
        foreach (var line in request.Lines)
            db.StockMovements.Add(new StockMovement(request.OutletId, line.ItemId, line.Quantity,
                StockMovementType.StockIn, request.Reference.Trim(), currentUser.UserId, now));
        audit.Write("Stock", request.OutletId, "StockIn", request);

        await db.SaveChangesAsync(ct);
        await stockLedger.ApplyAsync(request.Lines.GroupBy(l => l.ItemId)
            .Select(g => new StockChange(request.OutletId, g.Key, g.Sum(l => l.Quantity))), ct);
        await tx.CommitAsync(ct);
    }

    public async Task SetReorderLevelAsync(SetReorderLevelRequest request, CancellationToken ct)
    {
        await scope.EnsureAccessAsync(request.OutletId, ct);

        var stock = await db.Stocks.FirstOrDefaultAsync(s => s.OutletId == request.OutletId && s.ItemId == request.ItemId, ct);
        if (stock is null)
        {
            if (!await db.Items.AnyAsync(i => i.Id == request.ItemId, ct))
                throw new NotFoundException(nameof(Item), request.ItemId);
            db.Stocks.Add(new Domain.Entities.Stock(request.OutletId, request.ItemId, 0, request.ReorderLevel));
        }
        else
        {
            audit.Write("Stock", request.OutletId, "ReorderLevelChanged",
                new { request.ItemId, oldLevel = stock.ReorderLevel, newLevel = request.ReorderLevel });
            stock.SetReorderLevel(request.ReorderLevel);
        }
        await db.SaveChangesAsync(ct);
    }

    public async Task<PagedResult<StockMovementDto>> GetMovementsAsync(StockMovementQuery query, CancellationToken ct)
    {
        await scope.EnsureAccessAsync(query.OutletId, ct);
        var (page, pageSize) = Paging.Normalize(query.Page, query.PageSize);

        var movements = db.StockMovements.AsNoTracking().Where(m => m.OutletId == query.OutletId);
        if (query.ItemId is { } itemId) movements = movements.Where(m => m.ItemId == itemId);

        var total = await movements.CountAsync(ct);
        var items = await movements.OrderByDescending(m => m.CreatedAt)
            .Skip((page - 1) * pageSize).Take(pageSize)
            .Select(m => new StockMovementDto(m.Id, m.Item!.Name, m.Quantity, m.Type, m.Reference, m.CreatedAt,
                m.CreatedByUser == null ? "system" : m.CreatedByUser.FullName))
            .ToListAsync(ct);
        return new PagedResult<StockMovementDto>(items, page, pageSize, total);
    }

    private static IQueryable<StockDto> Project(IQueryable<Domain.Entities.Stock> stocks) =>
        stocks.Select(s => new StockDto(s.OutletId, s.Outlet!.Code, s.ItemId, s.Item!.Sku, s.Item.Name,
            s.Quantity, s.ReorderLevel, s.Quantity <= s.ReorderLevel));
}
