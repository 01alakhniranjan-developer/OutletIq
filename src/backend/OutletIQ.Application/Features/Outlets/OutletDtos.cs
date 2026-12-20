using FluentValidation;

namespace OutletIQ.Application.Features.Outlets;

public sealed record OutletDto(Guid Id, string Code, string Name, string City, string Area, bool IsActive);

public sealed record CreateOutletRequest(string Code, string Name, string City, string Area);

public sealed record UpdateOutletRequest(string Name, string City, string Area, bool IsActive);

public sealed class CreateOutletRequestValidator : AbstractValidator<CreateOutletRequest>
{
    public CreateOutletRequestValidator()
    {
        // Codes become bill-number prefixes, so keep them short and URL/print friendly.
        RuleFor(x => x.Code).NotEmpty().MaximumLength(10).Matches("^[A-Za-z0-9]+$")
            .WithMessage("Code may only contain letters and digits.");
        RuleFor(x => x.Name).NotEmpty().MaximumLength(100);
        RuleFor(x => x.City).NotEmpty().MaximumLength(60);
        RuleFor(x => x.Area).NotEmpty().MaximumLength(60);
    }
}

public sealed class UpdateOutletRequestValidator : AbstractValidator<UpdateOutletRequest>
{
    public UpdateOutletRequestValidator()
    {
        RuleFor(x => x.Name).NotEmpty().MaximumLength(100);
        RuleFor(x => x.City).NotEmpty().MaximumLength(60);
        RuleFor(x => x.Area).NotEmpty().MaximumLength(60);
    }
}
