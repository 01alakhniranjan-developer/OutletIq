namespace OutletIQ.Infrastructure.Ai;

public sealed class AiOptions
{
    public const string SectionName = "Ai";

    /// <summary>"Fake" (default, no network, deterministic) or "Anthropic".</summary>
    public string Provider { get; set; } = "Fake";

    /// <summary>API key for the real provider. Supply it through the environment (Ai__ApiKey), never in appsettings.</summary>
    public string? ApiKey { get; set; }

    public string Model { get; set; } = "claude-opus-5-5";

    public int TimeoutSeconds { get; set; } = 60;

    /// <summary>Upper bound on rows returned to the user (and sent back to the model to summarise).</summary>
    public int MaxRows { get; set; } = 200;

    /// <summary>PostgreSQL statement_timeout for AI queries, so one bad query cannot hog the database.</summary>
    public int StatementTimeoutMs { get; set; } = 5000;

    /// <summary>Database role the AI queries run as. Created by a migration with SELECT on the ai_* views only.</summary>
    public string ReaderRole { get; set; } = "outletiq_ai_reader";
}
