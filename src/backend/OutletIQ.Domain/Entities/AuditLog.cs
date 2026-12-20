using OutletIQ.Domain.Common;

namespace OutletIQ.Domain.Entities;

/// <summary>Who did what, to which record, and when. Rows are only ever inserted.</summary>
public class AuditLog : Entity
{
    private AuditLog() { }

    public AuditLog(string entityName, string entityId, string action, Guid? userId, string userName,
        DateTimeOffset timestamp, string? details)
    {
        EntityName = entityName;
        EntityId = entityId;
        Action = action;
        UserId = userId;
        UserName = userName;
        Timestamp = timestamp;
        Details = details;
    }

    public string EntityName { get; private set; } = null!;
    public string EntityId { get; private set; } = null!;
    public string Action { get; private set; } = null!;
    public Guid? UserId { get; private set; }
    public string UserName { get; private set; } = null!;
    public DateTimeOffset Timestamp { get; private set; }

    /// <summary>JSON with the before/after values or other context.</summary>
    public string? Details { get; private set; }
}
