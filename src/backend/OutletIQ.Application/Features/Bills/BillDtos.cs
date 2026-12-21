using FluentValidation;
using OutletIQ.Domain.Enums;

namespace OutletIQ.Application.Features.Bills;

// ---- Sync (offline-first) ----

public sealed record SyncBillLineDto(Guid ItemId, decimal Quantity, decimal UnitPrice, decimal GstRate);

public sealed record SyncBillDto(
    Guid Id,
    Guid OutletId,
    string BillNumber,
    DateOnly BusinessDate,
    DateTimeOffset BilledAt,
    PaymentMode PaymentMode,
    IReadOnlyList<SyncBillLineDto> Lines);

public sealed record SyncBillsRequest(string DeviceId, IReadOnlyList<SyncBillDto> Bills);

public enum SyncResultStatus
{
    /// <summary>Saved now.</summary>
    Created = 1,
    /// <summary>Already saved by an earlier attempt; safe for the device to drop it.</summary>
    Duplicate = 2,
    /// <summary>Cannot be saved (bad data or no access); the device must show it to the user.</summary>
    Rejected = 3
}

public sealed record SyncBillResult(Guid Id, string BillNumber, SyncResultStatus Status, string? Message = null);

public sealed record SyncBillsResponse(IReadOnlyList<SyncBillResult> Results);

// ---- Queries and void ----

public sealed record BillQuery(Guid? OutletId, DateOnly? From, DateOnly? To, BillStatus? Status, int? Page, int? PageSize);

public sealed record BillSummaryDto(
    Guid Id, Guid OutletId, string OutletCode, string BillNumber, DateOnly BusinessDate, DateTimeOffset BilledAt,
    PaymentMode PaymentMode, BillStatus Status, decimal GrandTotal, int ItemCount, string CashierName, bool IsLateEntry);

public sealed record BillLineDto(Guid ItemId, string ItemName, decimal Quantity, decimal UnitPrice, decimal GstRate,
    decimal TaxAmount, decimal LineTotal);

public sealed record BillDetailDto(
    Guid Id, Guid OutletId, string OutletCode, string BillNumber, DateOnly BusinessDate, DateTimeOffset BilledAt,
    PaymentMode PaymentMode, BillStatus Status, decimal GrandTotal, int ItemCount, string CashierName, bool IsLateEntry,
    decimal SubTotal, decimal TaxTotal, IReadOnlyList<BillLineDto> Lines,
    DateTimeOffset? VoidedAt, string? VoidedByName, string? VoidReason);

public sealed record VoidBillRequest(string Reason);

// ---- Validators ----

public sealed class SyncBillsRequestValidator : AbstractValidator<SyncBillsRequest>
{
    public const int MaxBillsPerCall = 200;

    public SyncBillsRequestValidator()
    {
        RuleFor(x => x.DeviceId).NotEmpty().MaximumLength(50);
        RuleFor(x => x.Bills).NotEmpty();
        RuleFor(x => x.Bills.Count).LessThanOrEqualTo(MaxBillsPerCall).When(x => x.Bills is not null)
            .WithMessage($"Send at most {MaxBillsPerCall} bills per call.");
        // Per-bill business problems are reported per bill as "Rejected", not as a 400 for the whole batch.
        // Only structural problems that make a bill unidentifiable fail the request.
        RuleForEach(x => x.Bills).ChildRules(b =>
        {
            b.RuleFor(x => x.Id).NotEmpty();
            b.RuleFor(x => x.BillNumber).NotEmpty().MaximumLength(40);
        });
    }
}

public sealed class VoidBillRequestValidator : AbstractValidator<VoidBillRequest>
{
    public VoidBillRequestValidator() => RuleFor(x => x.Reason).NotEmpty().MaximumLength(250);
}
