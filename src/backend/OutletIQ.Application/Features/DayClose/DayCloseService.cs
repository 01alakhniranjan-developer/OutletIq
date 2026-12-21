using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Options;
using OutletIQ.Application.Common;
using OutletIQ.Application.Common.Exceptions;
using OutletIQ.Application.Common.Interfaces;
using OutletIQ.Application.Common.Security;
using OutletIQ.Domain.Enums;

namespace OutletIQ.Application.Features.DayClose;

public sealed class DayCloseOptions
{
    public const string SectionName = "DayClose";

    /// <summary>A cash difference up to this many rupees still counts as Balanced.</summary>
    public decimal CashTolerance { get; set; } = 1m;
}

public interface IDayCloseService
{
    Task<DayClosePreviewDto> PreviewAsync(Guid outletId, DateOnly businessDate, CancellationToken ct);
    Task<DayCloseDto> CloseAsync(CloseDayRequest request, CancellationToken ct);
    Task<IReadOnlyList<DayCloseDto>> ListAsync(DayCloseQuery query, CancellationToken ct);
}

internal sealed class DayCloseService(
    IAppDbContext db,
    IOutletScope scope,
    IAuditWriter audit,
    ICurrentUser currentUser,
    TimeProvider clock,
    IBusinessClock businessClock,
    IOptions<DayCloseOptions> options) : IDayCloseService
{
    public async Task<DayClosePreviewDto> PreviewAsync(Guid outletId, DateOnly businessDate, CancellationToken ct)
    {
        await scope.EnsureAccessAsync(outletId, ct);

        // One grouped query: totals per (status, payment mode) for that outlet and day.
        var totals = await db.Bills.AsNoTracking()
            .Where(b => b.OutletId == outletId && b.BusinessDate == businessDate)
            .GroupBy(b => new { b.Status, b.PaymentMode })
            .Select(g => new { g.Key.Status, g.Key.PaymentMode, Count = g.Count(), Amount = g.Sum(b => b.GrandTotal) })
            .ToListAsync(ct);

        var completed = totals.Where(t => t.Status == BillStatus.Completed).ToList();
        decimal Sum(PaymentMode mode) => completed.Where(t => t.PaymentMode == mode).Sum(t => t.Amount);
        var cash = Sum(PaymentMode.Cash);

        var isClosed = await db.DayCloses.AnyAsync(d => d.OutletId == outletId && d.BusinessDate == businessDate, ct);

        return new DayClosePreviewDto(outletId, businessDate,
            BillCount: completed.Sum(t => t.Count),
            VoidedCount: totals.Where(t => t.Status == BillStatus.Voided).Sum(t => t.Count),
            TotalSales: completed.Sum(t => t.Amount),
            CashSales: cash, UpiSales: Sum(PaymentMode.Upi), CardSales: Sum(PaymentMode.Card),
            ExpectedCash: cash, // voided bills are excluded, so refunded cash is not expected in the drawer
            IsClosed: isClosed);
    }

    public async Task<DayCloseDto> CloseAsync(CloseDayRequest request, CancellationToken ct)
    {
        if (request.BusinessDate > businessClock.Today)
            throw new ConflictException("A future business day cannot be closed.");

        var preview = await PreviewAsync(request.OutletId, request.BusinessDate, ct);
        if (preview.IsClosed)
            throw new ConflictException("This business day is already closed for the outlet.");

        var dayClose = Domain.Entities.DayClose.Create(
            request.OutletId, request.BusinessDate, preview.BillCount, preview.TotalSales,
            preview.ExpectedCash, request.CountedCash, options.Value.CashTolerance,
            request.Notes, currentUser.UserId, clock.GetUtcNow());

        db.DayCloses.Add(dayClose);
        audit.Write(nameof(Domain.Entities.DayClose), dayClose.Id, "Closed",
            new { request.OutletId, request.BusinessDate, dayClose.ExpectedCash, dayClose.CountedCash, dayClose.Difference, dayClose.Status });

        try
        {
            await db.SaveChangesAsync(ct);
        }
        catch (DbUpdateException)
        {
            // Unique index (outlet_id, business_date) caught a parallel close of the same day.
            throw new ConflictException("This business day is already closed for the outlet.");
        }

        return (await ListAsync(new DayCloseQuery(request.OutletId, request.BusinessDate, request.BusinessDate), ct)).Single();
    }

    public async Task<IReadOnlyList<DayCloseDto>> ListAsync(DayCloseQuery query, CancellationToken ct)
    {
        var outletIds = await scope.ResolveAsync(query.OutletId, ct);
        var closes = db.DayCloses.AsNoTracking().Where(d => outletIds.Contains(d.OutletId));
        if (query.From is { } from) closes = closes.Where(d => d.BusinessDate >= from);
        if (query.To is { } to) closes = closes.Where(d => d.BusinessDate <= to);

        return await closes.OrderByDescending(d => d.BusinessDate).ThenBy(d => d.Outlet!.Code)
            .Select(d => new DayCloseDto(d.Id, d.OutletId, d.Outlet!.Code, d.BusinessDate, d.BillCount, d.TotalSales,
                d.ExpectedCash, d.CountedCash, d.Difference, d.Status, d.Notes, d.ClosedByUser!.FullName, d.ClosedAt))
            .Take(500)
            .ToListAsync(ct);
    }
}
