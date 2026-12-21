using Microsoft.EntityFrameworkCore;
using OutletIQ.Application.Common.Exceptions;
using OutletIQ.Application.Common.Interfaces;
using OutletIQ.Domain.Enums;

namespace OutletIQ.Application.Common.Security;

/// <summary>
/// Answers "which outlets may the current user see?". Every service that reads or writes
/// outlet data goes through this, so outlet-level security is enforced in one place
/// (row-level authorization), on top of the role checks done by [Authorize] in the API.
/// </summary>
public interface IOutletScope
{
    /// <summary>All outlet ids the current user can access.</summary>
    Task<IReadOnlyList<Guid>> GetAccessibleOutletIdsAsync(CancellationToken ct = default);

    /// <summary>Throws <see cref="ForbiddenException"/> when the outlet is outside the user's scope.</summary>
    Task EnsureAccessAsync(Guid outletId, CancellationToken ct = default);

    /// <summary>
    /// Turns an optional outlet filter into a concrete list: the one outlet (after checking access)
    /// or every outlet in scope when no filter is given.
    /// </summary>
    Task<IReadOnlyList<Guid>> ResolveAsync(Guid? requestedOutletId, CancellationToken ct = default);
}

internal sealed class OutletScope(ICurrentUser currentUser, IAppDbContext db) : IOutletScope
{
    private IReadOnlyList<Guid>? _cache;

    public async Task<IReadOnlyList<Guid>> GetAccessibleOutletIdsAsync(CancellationToken ct = default)
    {
        if (_cache is not null) return _cache;

        if (!currentUser.IsAuthenticated) return _cache = [];

        // Admin is not tied to outlets: they see everything, including outlets created after sign-in.
        _cache = currentUser.Role == Role.Admin
            ? await db.Outlets.AsNoTracking().Select(o => o.Id).ToListAsync(ct)
            : currentUser.AssignedOutletIds;

        return _cache;
    }

    public async Task EnsureAccessAsync(Guid outletId, CancellationToken ct = default)
    {
        var allowed = await GetAccessibleOutletIdsAsync(ct);
        if (!allowed.Contains(outletId))
            throw new ForbiddenException("You do not have access to this outlet.");
    }

    public async Task<IReadOnlyList<Guid>> ResolveAsync(Guid? requestedOutletId, CancellationToken ct = default)
    {
        if (requestedOutletId is { } id)
        {
            await EnsureAccessAsync(id, ct);
            return [id];
        }
        return await GetAccessibleOutletIdsAsync(ct);
    }
}
