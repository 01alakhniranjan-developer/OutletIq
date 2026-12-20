using FluentValidation;
using OutletIQ.Domain.Enums;

namespace OutletIQ.Application.Features.Stock;

public sealed record StockDto(Guid OutletId, string OutletCode, Guid ItemId, string Sku, string ItemName,
    decimal Quantity, decimal ReorderLevel, bool IsLow);

public sealed record StockInLine(Guid ItemId, decimal Quantity);

public sealed record StockInRequest(Guid OutletId, string Reference, IReadOnlyList<StockInLine> Lines);

public sealed record SetReorderLevelRequest(Guid OutletId, Guid ItemId, decimal ReorderLevel);

public sealed record StockMovementDto(Guid Id, string ItemName, decimal Quantity, StockMovementType Type,
    string Reference, DateTimeOffset CreatedAt, string CreatedByName);

public sealed record StockMovementQuery(Guid OutletId, Guid? ItemId, int? Page, int? PageSize);

public sealed class StockInRequestValidator : AbstractValidator<StockInRequest>
{
    public StockInRequestValidator()
    {
        RuleFor(x => x.OutletId).NotEmpty();
        RuleFor(x => x.Reference).NotEmpty().MaximumLength(60);
        RuleFor(x => x.Lines).NotEmpty();
        RuleForEach(x => x.Lines).ChildRules(l =>
        {
            l.RuleFor(x => x.ItemId).NotEmpty();
            l.RuleFor(x => x.Quantity).GreaterThan(0).LessThan(1_000_000);
        });
    }
}

public sealed class SetReorderLevelRequestValidator : AbstractValidator<SetReorderLevelRequest>
{
    public SetReorderLevelRequestValidator()
    {
        RuleFor(x => x.OutletId).NotEmpty();
        RuleFor(x => x.ItemId).NotEmpty();
        RuleFor(x => x.ReorderLevel).GreaterThanOrEqualTo(0).LessThan(1_000_000);
    }
}
