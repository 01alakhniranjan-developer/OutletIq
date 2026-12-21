using FluentValidation;
using OutletIQ.Domain.Enums;

namespace OutletIQ.Application.Features.Reports;

public sealed record ReportQuery(DateOnly? From, DateOnly? To, Guid? OutletId, int? Top);

public sealed record PaymentModeTotalDto(PaymentMode PaymentMode, decimal Amount, int BillCount);

public sealed record SalesSummaryDto(decimal TotalSales, int BillCount, decimal AverageBillValue, int VoidedCount,
    IReadOnlyList<PaymentModeTotalDto> ByPaymentMode);

public sealed record TopOutletDto(Guid OutletId, string OutletCode, string OutletName, decimal TotalSales, int BillCount);

public sealed record TopItemDto(Guid ItemId, string ItemName, decimal Quantity, decimal TotalSales);

public sealed record DailySalesDto(DateOnly BusinessDate, decimal TotalSales);

public sealed record DayComparisonDto(string DayName, decimal ThisWeek, decimal LastWeek);

public sealed record WeeklyComparisonDto(IReadOnlyList<DayComparisonDto> Days, decimal ThisWeekTotal,
    decimal LastWeekTotal, decimal ChangePercent);

public sealed class ReportQueryValidator : AbstractValidator<ReportQuery>
{
    public ReportQueryValidator()
    {
        RuleFor(x => x).Must(q => q.From is null || q.To is null || q.From <= q.To)
            .WithName("from").WithMessage("'from' must be on or before 'to'.");
        RuleFor(x => x).Must(q => q.From is null || q.To is null || q.To.Value.DayNumber - q.From.Value.DayNumber <= 366)
            .WithName("to").WithMessage("The date range can be at most one year.");
        RuleFor(x => x.Top).InclusiveBetween(1, 50).When(x => x.Top.HasValue);
    }
}
