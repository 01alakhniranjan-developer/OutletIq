using FluentValidation;
using Microsoft.EntityFrameworkCore;
using OutletIQ.Application.Common.Exceptions;
using OutletIQ.Application.Common.Interfaces;
using OutletIQ.Application.Common.Security;
using OutletIQ.Application.Features.Auth;
using OutletIQ.Domain.Entities;
using OutletIQ.Domain.Enums;

namespace OutletIQ.Application.Features.Users;

public sealed record UserDto(Guid Id, string UserName, string FullName, Role Role, bool IsActive, IReadOnlyList<OutletRef> Outlets);

public sealed record CreateUserRequest(string UserName, string FullName, string Password, Role Role, IReadOnlyList<Guid> OutletIds);

public sealed class CreateUserRequestValidator : AbstractValidator<CreateUserRequest>
{
    public CreateUserRequestValidator()
    {
        RuleFor(x => x.UserName).NotEmpty().MaximumLength(50).Matches("^[A-Za-z0-9._-]+$");
        RuleFor(x => x.FullName).NotEmpty().MaximumLength(100);
        RuleFor(x => x.Password).NotEmpty().MinimumLength(8).MaximumLength(100)
            .Matches("[A-Z]").WithMessage("Password needs an upper-case letter.")
            .Matches("[a-z]").WithMessage("Password needs a lower-case letter.")
            .Matches("[0-9]").WithMessage("Password needs a digit.");
        RuleFor(x => x.Role).IsInEnum();
        RuleFor(x => x.OutletIds).NotNull();
        // Outlet staff belong to exactly one outlet; area managers to one or more; admins see all.
        RuleFor(x => x.OutletIds).Must(ids => ids.Count == 1)
            .When(x => x.Role is Role.Cashier or Role.OutletManager)
            .WithMessage("Cashiers and outlet managers must be assigned to exactly one outlet.");
        RuleFor(x => x.OutletIds).NotEmpty().When(x => x.Role == Role.AreaManager)
            .WithMessage("An area manager needs at least one outlet.");
    }
}

public interface IUserService
{
    Task<IReadOnlyList<UserDto>> GetAllAsync(CancellationToken ct);
    Task<UserDto> CreateAsync(CreateUserRequest request, CancellationToken ct);
}

internal sealed class UserService(IAppDbContext db, IPasswordHasher hasher, IAuditWriter audit) : IUserService
{
    public async Task<IReadOnlyList<UserDto>> GetAllAsync(CancellationToken ct)
    {
        var users = await db.Users.AsNoTracking().Include(u => u.Outlets).ThenInclude(o => o.Outlet)
            .OrderBy(u => u.UserName).ToListAsync(ct);
        return users.Select(ToDto).ToList();
    }

    public async Task<UserDto> CreateAsync(CreateUserRequest request, CancellationToken ct)
    {
        var userName = request.UserName.Trim().ToLowerInvariant();
        if (await db.Users.AnyAsync(u => u.UserName == userName, ct))
            throw new ConflictException($"User name '{userName}' is already taken.");

        var outletIds = request.Role == Role.Admin ? [] : request.OutletIds.Distinct().ToList();
        var known = await db.Outlets.CountAsync(o => outletIds.Contains(o.Id), ct);
        if (known != outletIds.Count) throw new NotFoundException(nameof(Outlet), "one or more outlets");

        var user = new User(userName, request.FullName, request.Role);
        user.SetPasswordHash(hasher.Hash(user, request.Password));
        user.AssignOutlets(outletIds);
        db.Users.Add(user);
        // Never write the password (or its hash) to the audit log.
        audit.Write(nameof(User), user.Id, "Created", new { user.UserName, user.FullName, user.Role, outletIds });
        await db.SaveChangesAsync(ct);

        return (await GetAllAsync(ct)).Single(u => u.Id == user.Id);
    }

    private static UserDto ToDto(User u) => new(u.Id, u.UserName, u.FullName, u.Role, u.IsActive,
        u.Outlets.Where(o => o.Outlet is not null)
            .Select(o => new OutletRef(o.OutletId, o.Outlet!.Code, o.Outlet.Name))
            .OrderBy(o => o.Code).ToList());
}
