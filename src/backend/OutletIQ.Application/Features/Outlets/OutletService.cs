using Microsoft.EntityFrameworkCore;
using OutletIQ.Application.Common.Exceptions;
using OutletIQ.Application.Common.Interfaces;
using OutletIQ.Application.Common.Security;
using OutletIQ.Domain.Entities;

namespace OutletIQ.Application.Features.Outlets;

public interface IOutletService
{
    Task<IReadOnlyList<OutletDto>> GetAllAsync(CancellationToken ct);
    Task<OutletDto> CreateAsync(CreateOutletRequest request, CancellationToken ct);
    Task<OutletDto> UpdateAsync(Guid id, UpdateOutletRequest request, CancellationToken ct);
}

internal sealed class OutletService(IAppDbContext db, IOutletScope scope, IAuditWriter audit) : IOutletService
{
    public async Task<IReadOnlyList<OutletDto>> GetAllAsync(CancellationToken ct)
    {
        var ids = await scope.GetAccessibleOutletIdsAsync(ct);
        return await db.Outlets.AsNoTracking()
            .Where(o => ids.Contains(o.Id))
            .OrderBy(o => o.Code)
            .Select(o => new OutletDto(o.Id, o.Code, o.Name, o.City, o.Area, o.IsActive))
            .ToListAsync(ct);
    }

    public async Task<OutletDto> CreateAsync(CreateOutletRequest request, CancellationToken ct)
    {
        var code = Outlet.NormalizeCode(request.Code);
        if (await db.Outlets.AnyAsync(o => o.Code == code, ct))
            throw new ConflictException($"Outlet code '{code}' already exists.");

        var outlet = new Outlet(code, request.Name, request.City, request.Area);
        db.Outlets.Add(outlet);
        audit.Write(nameof(Outlet), outlet.Id, "Created", request);
        await db.SaveChangesAsync(ct);
        return ToDto(outlet);
    }

    public async Task<OutletDto> UpdateAsync(Guid id, UpdateOutletRequest request, CancellationToken ct)
    {
        var outlet = await db.Outlets.FirstOrDefaultAsync(o => o.Id == id, ct)
            ?? throw new NotFoundException(nameof(Outlet), id);

        var before = ToDto(outlet);
        outlet.Update(request.Name, request.City, request.Area, request.IsActive);
        audit.Write(nameof(Outlet), outlet.Id, "Updated", new { before, after = request });
        await db.SaveChangesAsync(ct);
        return ToDto(outlet);
    }

    private static OutletDto ToDto(Outlet o) => new(o.Id, o.Code, o.Name, o.City, o.Area, o.IsActive);
}
