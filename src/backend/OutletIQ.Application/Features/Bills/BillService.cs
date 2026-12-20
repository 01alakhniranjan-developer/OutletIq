using Microsoft.EntityFrameworkCore;
using OutletIQ.Application.Common.Exceptions;
using OutletIQ.Application.Common.Interfaces;
using OutletIQ.Application.Common.Models;
using OutletIQ.Application.Common.Security;
using OutletIQ.Domain.Entities;
using OutletIQ.Domain.Enums;

namespace OutletIQ.Application.Features.Bills;

public interface IBillService
{
    Task<PagedResult<BillSummaryDto>> SearchAsync(BillQuery query, CancellationToken ct);
    Task<BillDetailDto> GetAsync(Guid id, CancellationToken ct);
    Task<BillDetailDto> VoidAsync(Guid id, VoidBillRequest request, CancellationToken ct);
}

internal sealed class BillService(
    IAppDbContext db,
    IOutletScope scope,
    IStockLedger stockLedger,
    IAuditWriter audit,
    ICurrentUser currentUser,
    TimeProvider clock) : IBillService
{
    public async Task<PagedResult<BillSummaryDto>> SearchAsync(BillQuery query, CancellationToken ct)
    {
        var outletIds = await scope.ResolveAsync(query.OutletId, ct);
        var (page, pageSize) = Paging.Normalize(query.Page, query.PageSize);

        var bills = db.Bills.AsNoTracking().Where(b => outletIds.Contains(b.OutletId));
        if (query.From is { } from) bills = bills.Where(b => b.BusinessDate >= from);
        if (query.To is { } to) bills = bills.Where(b => b.BusinessDate <= to);
        if (query.Status is { } status) bills = bills.Where(b => b.Status == status);

        var total = await bills.CountAsync(ct);
        var items = await bills
            .OrderByDescending(b => b.BilledAt)
            .Skip((page - 1) * pageSize).Take(pageSize)
            .Select(b => new BillSummaryDto(b.Id, b.OutletId, b.Outlet!.Code, b.BillNumber, b.BusinessDate, b.BilledAt,
                b.PaymentMode, b.Status, b.GrandTotal, b.Lines.Count, b.Cashier!.FullName, b.IsLateEntry))
            .ToListAsync(ct);

        return new PagedResult<BillSummaryDto>(items, page, pageSize, total);
    }

    public async Task<BillDetailDto> GetAsync(Guid id, CancellationToken ct)
    {
        var bill = await LoadAsync(id, ct, tracking: false);
        return ToDetail(bill);
    }

    /// <summary>
    /// Void = cancel. The bill row stays (status Voided + who/when/why), stock goes back
    /// with a SaleReversal movement, and an audit entry is written, all in one transaction.
    /// </summary>
    public async Task<BillDetailDto> VoidAsync(Guid id, VoidBillRequest request, CancellationToken ct)
    {
        var bill = await LoadAsync(id, ct, tracking: true);

        if (await db.DayCloses.AnyAsync(d => d.OutletId == bill.OutletId && d.BusinessDate == bill.BusinessDate, ct))
            throw new ConflictException("This business day is already closed, so its bills can no longer be voided.");

        var now = clock.GetUtcNow();
        bill.Void(currentUser.UserId, request.Reason, now); // throws DomainException if already voided

        await using var tx = await db.Database.BeginTransactionAsync(ct);
        foreach (var line in bill.Lines)
            db.StockMovements.Add(new StockMovement(bill.OutletId, line.ItemId, line.Quantity,
                StockMovementType.SaleReversal, $"VOID {bill.BillNumber}", currentUser.UserId, now));
        audit.Write(nameof(Bill), bill.Id, "Voided", new { bill.BillNumber, bill.GrandTotal, request.Reason });

        await db.SaveChangesAsync(ct);
        await stockLedger.ApplyAsync(
            bill.Lines.GroupBy(l => l.ItemId).Select(g => new StockChange(bill.OutletId, g.Key, g.Sum(l => l.Quantity))), ct);
        await tx.CommitAsync(ct);

        return await GetAsync(id, ct);
    }

    private async Task<Bill> LoadAsync(Guid id, CancellationToken ct, bool tracking)
    {
        var query = db.Bills.Include(b => b.Lines).Include(b => b.Outlet).Include(b => b.Cashier).Include(b => b.VoidedByUser);
        var bill = await (tracking ? query : query.AsNoTracking()).FirstOrDefaultAsync(b => b.Id == id, ct)
            ?? throw new NotFoundException(nameof(Bill), id);

        // Hide bills of other outlets as "not found" rather than "forbidden": do not leak that the id exists.
        var allowed = await scope.GetAccessibleOutletIdsAsync(ct);
        if (!allowed.Contains(bill.OutletId)) throw new NotFoundException(nameof(Bill), id);
        return bill;
    }

    private static BillDetailDto ToDetail(Bill b) => new(
        b.Id, b.OutletId, b.Outlet!.Code, b.BillNumber, b.BusinessDate, b.BilledAt, b.PaymentMode, b.Status,
        b.GrandTotal, b.Lines.Count, b.Cashier?.FullName ?? "", b.IsLateEntry, b.SubTotal, b.TaxTotal,
        b.Lines.Select(l => new BillLineDto(l.ItemId, l.ItemName, l.Quantity, l.UnitPrice, l.GstRate, l.TaxAmount, l.LineTotal))
            .ToList(),
        b.VoidedAt, b.VoidedByUser?.FullName, b.VoidReason);
}
