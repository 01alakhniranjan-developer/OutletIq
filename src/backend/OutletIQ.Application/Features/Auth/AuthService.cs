using Microsoft.EntityFrameworkCore;
using OutletIQ.Application.Common.Exceptions;
using OutletIQ.Application.Common.Interfaces;
using OutletIQ.Domain.Entities;
using OutletIQ.Domain.Enums;

namespace OutletIQ.Application.Features.Auth;

public interface IAuthService
{
    Task<LoginResponse> LoginAsync(LoginRequest request, CancellationToken ct);
    Task<CurrentUserDto> GetCurrentUserAsync(CancellationToken ct);
}

internal sealed class AuthService(
    IAppDbContext db,
    IPasswordHasher passwordHasher,
    ITokenService tokenService,
    ICurrentUser currentUser) : IAuthService
{
    public async Task<LoginResponse> LoginAsync(LoginRequest request, CancellationToken ct)
    {
        var userName = request.UserName.Trim().ToLowerInvariant();
        var user = await db.Users.Include(u => u.Outlets)
            .FirstOrDefaultAsync(u => u.UserName == userName, ct);

        // Same error for "no such user", "inactive" and "wrong password",
        // so the API does not reveal which user names exist.
        if (user is null || !user.IsActive || !passwordHasher.Verify(user, request.Password))
            throw new UnauthorizedException();

        var outlets = await LoadOutletsAsync(user, ct);
        var (token, expiresAt) = tokenService.CreateToken(user, outlets.Select(o => o.Id).ToList());
        return new LoginResponse(token, expiresAt, ToDto(user, outlets));
    }

    public async Task<CurrentUserDto> GetCurrentUserAsync(CancellationToken ct)
    {
        var user = await db.Users.AsNoTracking().Include(u => u.Outlets)
            .FirstOrDefaultAsync(u => u.Id == currentUser.UserId, ct)
            ?? throw new UnauthorizedException("User no longer exists.");

        return ToDto(user, await LoadOutletsAsync(user, ct));
    }

    private async Task<List<OutletRef>> LoadOutletsAsync(User user, CancellationToken ct)
    {
        var query = db.Outlets.AsNoTracking().Where(o => o.IsActive);
        if (user.Role != Role.Admin)
        {
            var ids = user.Outlets.Select(o => o.OutletId).ToList();
            query = query.Where(o => ids.Contains(o.Id));
        }
        return await query.OrderBy(o => o.Code).Select(o => new OutletRef(o.Id, o.Code, o.Name)).ToListAsync(ct);
    }

    private static CurrentUserDto ToDto(User user, IReadOnlyList<OutletRef> outlets) =>
        new(user.Id, user.UserName, user.FullName, user.Role, outlets);
}
