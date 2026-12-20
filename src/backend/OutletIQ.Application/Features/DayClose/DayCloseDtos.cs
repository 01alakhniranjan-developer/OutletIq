using FluentValidation;
using OutletIQ.Domain.Enums;

namespace OutletIQ.Application.Features.DayClose;

public sealed record DayClosePreviewDto(Guid OutletId, DateOnly BusinessDate, int BillCount, int VoidedCount,
    decimal TotalSales, decimal CashSales, decimal UpiSales, decimal CardSales, decimal ExpectedCash, bool IsClosed);

public sealed record CloseDayRequest(Guid OutletId, DateOnly BusinessDate, decimal CountedCash, string? Notes);

public sealed record DayCloseDto(Guid Id, Guid OutletId, string OutletCode, DateOnly BusinessDate, int BillCount,
    decimal TotalSales, decimal ExpectedCash, decimal CountedCash, decimal Difference, DayCloseStatus Status,
    string? Notes, string ClosedByName, DateTimeOffset ClosedAt);

public sealed record DayCloseQuery(Guid? OutletId, DateOnly? From, DateOnly? To);

public sealed class CloseDayRequestValidator : AbstractValidator<CloseDayRequest>
{
    public CloseDayRequestValidator()
    {
        RuleFor(x => x.OutletId).NotEmpty();
        RuleFor(x => x.BusinessDate).NotEmpty();
        RuleFor(x => x.CountedCash).GreaterThanOrEqualTo(0).LessThan(100_000_000);
        RuleFor(x => x.Notes).MaximumLength(500);
    }
}
