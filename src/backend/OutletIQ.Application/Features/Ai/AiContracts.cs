namespace OutletIQ.Application.Features.Ai;

/// <summary>Everything a model needs to write SQL for one question.</summary>
public sealed record SqlGenerationRequest(string Question, string SchemaDescription, DateOnly Today);

/// <summary>Tabular result of the AI query, already converted to JSON-friendly values.</summary>
public sealed record AiQueryResult(IReadOnlyList<string> Columns, IReadOnlyList<object?[]> Rows);

/// <summary>
/// A language model that turns a question into SQL and a result back into words.
/// Implementations live in Infrastructure (a deterministic fake for dev/tests, plus
/// OpenAI-compatible and Anthropic HTTP clients). Which one is used is pure configuration.
/// </summary>
public interface IAiSqlProvider
{
    Task<string> GenerateSqlAsync(SqlGenerationRequest request, CancellationToken ct);
    Task<string> SummarizeAsync(string question, AiQueryResult result, CancellationToken ct);
}

/// <summary>Runs an already-validated SELECT with read-only rights, limited to the given outlets.</summary>
public interface IAiQueryExecutor
{
    Task<AiQueryResult> ExecuteAsync(string sql, IReadOnlyList<Guid> outletIds, CancellationToken ct);
}
