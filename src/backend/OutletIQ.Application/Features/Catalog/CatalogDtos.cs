using FluentValidation;
using OutletIQ.Domain.Common;

namespace OutletIQ.Application.Features.Catalog;

public sealed record CategoryDto(Guid Id, string Name);

public sealed record CreateCategoryRequest(string Name);

public sealed record ItemDto(Guid Id, string Sku, string Name, Guid CategoryId, string CategoryName,
    decimal GstRate, string Unit, bool IsActive);

public sealed record CreateItemRequest(string Sku, string Name, Guid CategoryId, decimal GstRate, string Unit);

public sealed record UpdateItemRequest(string Name, Guid CategoryId, decimal GstRate, string Unit, bool IsActive);

public sealed class CreateCategoryRequestValidator : AbstractValidator<CreateCategoryRequest>
{
    public CreateCategoryRequestValidator() => RuleFor(x => x.Name).NotEmpty().MaximumLength(60);
}

public sealed class CreateItemRequestValidator : AbstractValidator<CreateItemRequest>
{
    public CreateItemRequestValidator()
    {
        RuleFor(x => x.Sku).NotEmpty().MaximumLength(30);
        RuleFor(x => x.Name).NotEmpty().MaximumLength(100);
        RuleFor(x => x.CategoryId).NotEmpty();
        RuleFor(x => x.GstRate).Must(GstRates.IsValid)
            .WithMessage($"GST rate must be one of: {string.Join(", ", GstRates.Allowed)}.");
        RuleFor(x => x.Unit).NotEmpty().MaximumLength(20);
    }
}

public sealed class UpdateItemRequestValidator : AbstractValidator<UpdateItemRequest>
{
    public UpdateItemRequestValidator()
    {
        RuleFor(x => x.Name).NotEmpty().MaximumLength(100);
        RuleFor(x => x.CategoryId).NotEmpty();
        RuleFor(x => x.GstRate).Must(GstRates.IsValid)
            .WithMessage($"GST rate must be one of: {string.Join(", ", GstRates.Allowed)}.");
        RuleFor(x => x.Unit).NotEmpty().MaximumLength(20);
    }
}
