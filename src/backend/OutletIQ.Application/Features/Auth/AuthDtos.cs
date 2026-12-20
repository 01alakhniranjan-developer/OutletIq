using FluentValidation;
using OutletIQ.Domain.Enums;

namespace OutletIQ.Application.Features.Auth;

public sealed record LoginRequest(string UserName, string Password);

public sealed record OutletRef(Guid Id, string Code, string Name);

public sealed record CurrentUserDto(Guid Id, string UserName, string FullName, Role Role, IReadOnlyList<OutletRef> Outlets);

public sealed record LoginResponse(string AccessToken, DateTimeOffset ExpiresAt, CurrentUserDto User);

public sealed class LoginRequestValidator : AbstractValidator<LoginRequest>
{
    public LoginRequestValidator()
    {
        RuleFor(x => x.UserName).NotEmpty().MaximumLength(100);
        RuleFor(x => x.Password).NotEmpty().MaximumLength(200);
    }
}
