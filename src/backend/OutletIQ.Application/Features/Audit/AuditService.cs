using Microsoft.EntityFrameworkCore;
using OutletIQ.Application.Common.Interfaces;
using OutletIQ.Application.Common.Models;

namespace OutletIQ.Application.Features.Audit;

public sealed record AuditLogDto(Guid Id, string EntityName, string EntityId, string Action, string UserName,
    DateTimeOffset Timestamp, string? Details);

public sealed record AuditQuery(string? EntityName, DateTimeOffset? From, DateTimeOffset? To, int? Page, int? PageSize);

public interface IAuditService
{
    Task<PagedResult<AuditLogDto>> SearchAsync(AuditQuery query, CancellationToken ct);
}

internal sealed class AuditService(IAppDbContext db) : IAuditService
{
    public async Task<PagedResult<AuditLogDto>> SearchAsync(AuditQuery query, CancellationToken ct)
    {
        var (page, pageSize) = Paging.Normalize(query.Page, query.PageSize);
        var logs = db.AuditLogs.AsNoTracking();
        if (!string.IsNullOrWhiteSpace(query.EntityName)) logs = logs.Where(a => a.EntityName == query.EntityName);
        if (query.From is { } from) logs = logs.Where(a => a.Timestamp >= from);
        if (query.To is { } to) logs = logs.Where(a => a.Timestamp <= to);

        var total = await logs.CountAsync(ct);
        var items = await logs.OrderByDescending(a => a.Timestamp)
            .Skip((page - 1) * pageSize).Take(pageSize)
            .Select(a => new AuditLogDto(a.Id, a.EntityName, a.EntityId, a.Action, a.UserName, a.Timestamp, a.Details))
            .ToListAsync(ct);
        return new PagedResult<AuditLogDto>(items, page, pageSize, total);
    }
}
