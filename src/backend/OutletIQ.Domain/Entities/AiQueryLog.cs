using OutletIQ.Domain.Common;

namespace OutletIQ.Domain.Entities;

/// <summary>Every AI question, the SQL generated for it and whether it ran. Useful for audit and for improving prompts.</summary>
public class AiQueryLog : Entity
{
    private AiQueryLog() { }

    public AiQueryLog(Guid userId, string question, string? generatedSql, bool succeeded, string? error,
        int rowCount, long elapsedMs, DateTimeOffset createdAt)
    {
        UserId = userId;
        Question = question;
        GeneratedSql = generatedSql;
        Succeeded = succeeded;
        Error = error;
        RowCount = rowCount;
        ElapsedMs = elapsedMs;
        CreatedAt = createdAt;
    }

    public Guid UserId { get; private set; }
    public string Question { get; private set; } = null!;
    public string? GeneratedSql { get; private set; }
    public bool Succeeded { get; private set; }
    public string? Error { get; private set; }
    public int RowCount { get; private set; }
    public long ElapsedMs { get; private set; }
    public DateTimeOffset CreatedAt { get; private set; }
}
