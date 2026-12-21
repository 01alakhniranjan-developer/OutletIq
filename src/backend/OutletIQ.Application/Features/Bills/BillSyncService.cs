using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Logging;
using OutletIQ.Application.Common.Interfaces;
using OutletIQ.Application.Common.Security;
using OutletIQ.Domain.Common;
using OutletIQ.Domain.Entities;
using OutletIQ.Domain.Enums;

namespace OutletIQ.Application.Features.Bills;

public interface IBillSyncService
{
    Task<SyncBillsResponse> SyncAsync(SyncBillsRequest request, CancellationToken ct);
}

/// <summary>
/// Receives bills that POS devices created (possibly while offline) and stores them exactly once.
///
/// How "no duplicate, no lost bill" is achieved:
/// 1. The device generates the bill id (GUID) at sale time. That id is the idempotency key.
/// 2. The device keeps the bill in its outbox until the server answers Created or Duplicate.
///    If the response is lost (network drop), the device simply sends the same bill again.
/// 3. The server checks the id first: already there → Duplicate, nothing is written twice.
/// 4. The primary key on bills.id is the final guard: if two requests race, the database
///    rejects the second insert and we report it as Duplicate.
/// 5. Each bill has its own transaction, so one bad bill never blocks the good ones.
/// </summary>
internal sealed class BillSyncService(
    IAppDbContext db,
    IOutletScope scope,
    IStockLedger stockLedger,
    ICurrentUser currentUser,
    TimeProvider clock,
    ILogger<BillSyncService> logger) : IBillSyncService
{
    public async Task<SyncBillsResponse> SyncAsync(SyncBillsRequest request, CancellationToken ct)
    {
        var allowedOutlets = await scope.GetAccessibleOutletIdsAsync(ct);

        // Load every referenced item once instead of once per line (avoids N+1 queries).
        var itemIds = request.Bills.SelectMany(b => b.Lines ?? []).Select(l => l.ItemId).Distinct().ToList();
        var items = await db.Items.AsNoTracking()
            .Where(i => itemIds.Contains(i.Id))
            .ToDictionaryAsync(i => i.Id, i => i.Name, ct);

        var results = new List<SyncBillResult>(request.Bills.Count);
        foreach (var bill in request.Bills)
            results.Add(await SyncOneAsync(bill, request.DeviceId, allowedOutlets, items, ct));

        logger.LogInformation("Sync from device {DeviceId}: {Created} created, {Duplicate} duplicate, {Rejected} rejected",
            request.DeviceId,
            results.Count(r => r.Status == SyncResultStatus.Created),
            results.Count(r => r.Status == SyncResultStatus.Duplicate),
            results.Count(r => r.Status == SyncResultStatus.Rejected));

        return new SyncBillsResponse(results);
    }

    private async Task<SyncBillResult> SyncOneAsync(
        SyncBillDto dto, string deviceId, IReadOnlyList<Guid> allowedOutlets,
        IReadOnlyDictionary<Guid, string> items, CancellationToken ct)
    {
        var billNumber = dto.BillNumber.Trim().ToUpperInvariant();
        SyncBillResult Rejected(string message) => new(dto.Id, billNumber, SyncResultStatus.Rejected, message);

        // Idempotency check first: a retry of an already-saved bill is always fine,
        // even if something else about it would now be rejected.
        if (await db.Bills.AnyAsync(b => b.Id == dto.Id, ct))
            return new SyncBillResult(dto.Id, billNumber, SyncResultStatus.Duplicate);

        if (!allowedOutlets.Contains(dto.OutletId))
            return Rejected("You do not have access to this outlet.");

        if (dto.Lines is null || dto.Lines.Count == 0)
            return Rejected("A bill needs at least one line.");

        var missingItem = dto.Lines.FirstOrDefault(l => !items.ContainsKey(l.ItemId));
        if (missingItem is not null)
            return Rejected($"Unknown item {missingItem.ItemId}.");

        if (await db.Bills.AnyAsync(b => b.OutletId == dto.OutletId && b.BillNumber == billNumber, ct))
            return Rejected($"Bill number {billNumber} is already used by another bill at this outlet.");

        Bill bill;
        try
        {
            bill = Bill.Create(
                dto.Id, dto.OutletId, billNumber, dto.BusinessDate, dto.BilledAt, dto.PaymentMode,
                currentUser.UserId, deviceId,
                dto.Lines.Select(l => new BillLineInput(l.ItemId, items[l.ItemId], l.Quantity, l.UnitPrice, l.GstRate)),
                clock.GetUtcNow());
        }
        catch (DomainException ex)
        {
            return Rejected(ex.Message);
        }

        // An offline bill may arrive after its day was closed. We never drop a real sale:
        // it is saved and flagged so the manager can see the day total changed after closing.
        if (await db.DayCloses.AnyAsync(d => d.OutletId == dto.OutletId && d.BusinessDate == dto.BusinessDate, ct))
            bill.MarkAsLateEntry();

        await using var tx = await db.Database.BeginTransactionAsync(ct);
        try
        {
            db.Bills.Add(bill);
            foreach (var line in bill.Lines)
                db.StockMovements.Add(new StockMovement(bill.OutletId, line.ItemId, -line.Quantity,
                    StockMovementType.Sale, bill.BillNumber, currentUser.UserId, clock.GetUtcNow()));

            await db.SaveChangesAsync(ct);
            await stockLedger.ApplyAsync(
                bill.Lines.GroupBy(l => l.ItemId)
                    .Select(g => new StockChange(bill.OutletId, g.Key, -g.Sum(l => l.Quantity))), ct);
            await tx.CommitAsync(ct);
            return new SyncBillResult(bill.Id, bill.BillNumber, SyncResultStatus.Created);
        }
        catch (DbUpdateException ex)
        {
            await tx.RollbackAsync(ct);
            db.ChangeTracker.Clear();

            // Lost a race with a parallel request carrying the same bill: the unique
            // constraints fired. Re-check to tell the device what actually happened.
            if (await db.Bills.AnyAsync(b => b.Id == dto.Id, ct))
                return new SyncBillResult(dto.Id, billNumber, SyncResultStatus.Duplicate);
            if (await db.Bills.AnyAsync(b => b.OutletId == dto.OutletId && b.BillNumber == billNumber, ct))
                return Rejected($"Bill number {billNumber} is already used by another bill at this outlet.");

            logger.LogError(ex, "Failed to save synced bill {BillId}", dto.Id);
            throw;
        }
        finally
        {
            db.ChangeTracker.Clear();
        }
    }
}
