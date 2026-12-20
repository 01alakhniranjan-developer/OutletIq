using FluentValidation;

namespace OutletIQ.Application.Features.Prices;

public sealed record OutletPriceDto(Guid ItemId, string Sku, string ItemName, decimal Price);

public sealed record PriceEntry(Guid ItemId, decimal Price);

public sealed record SetPricesRequest(IReadOnlyList<PriceEntry> Prices);

public sealed class SetPricesRequestValidator : AbstractValidator<SetPricesRequest>
{
    public SetPricesRequestValidator()
    {
        RuleFor(x => x.Prices).NotEmpty();
        RuleFor(x => x.Prices.Count).LessThanOrEqualTo(1000).When(x => x.Prices is not null);
        RuleForEach(x => x.Prices).ChildRules(p =>
        {
            p.RuleFor(e => e.ItemId).NotEmpty();
            p.RuleFor(e => e.Price).GreaterThanOrEqualTo(0).LessThan(1_000_000);
        });
        RuleFor(x => x.Prices).Must(p => p.Select(e => e.ItemId).Distinct().Count() == p.Count)
            .When(x => x.Prices is not null)
            .WithMessage("Each item may appear only once.");
    }
}
