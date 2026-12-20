using System.Text.Json;
using OutletIQ.Application.Common.Interfaces;
using OutletIQ.Domain.Entities;

namespace OutletIQ.Application.Common.Security;

/// <summary>
/// Adds an audit row to the current unit of work. The row is saved in the same
/// SaveChanges/transaction as the business change, so an action and its audit entry
/// either both happen or neither does.
/// </summary>
public interface IAuditWriter
{
    void Write(string entityName, object entityId, string action, object? details = null);
}

internal sealed class AuditWriter(IAppDbContext db, ICurrentUser currentUser, TimeProvider clock) : IAuditWriter
{
    private static readonly JsonSerializerOptions JsonOptions = new(JsonSerializerDefaults.Web);

    public void Write(string entityName, object entityId, string action, object? details = null)
    {
        db.AuditLogs.Add(new AuditLog(
            entityName,
            entityId.ToString()!,
            action,
            currentUser.IsAuthenticated ? currentUser.UserId : null,
            currentUser.IsAuthenticated ? currentUser.UserName : "system",
            clock.GetUtcNow(),
            details is null ? null : JsonSerializer.Serialize(details, JsonOptions)));
    }
}
