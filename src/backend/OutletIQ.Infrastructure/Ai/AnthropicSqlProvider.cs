using System.Text;
using System.Text.Json;
using Anthropic;
using Anthropic.Models.Beta.Messages;
using Microsoft.Extensions.Options;
using OutletIQ.Application.Features.Ai;

namespace OutletIQ.Infrastructure.Ai;

/// <summary>
/// Text-to-SQL with Claude through the official Anthropic .NET SDK.
/// The model only ever sees the schema of the ai_* views and, for the summary,
/// at most 30 result rows. It never gets a database connection.
/// Server-side refusal fallbacks are enabled, so a rare safety decline is retried
/// on a fallback model inside the same call.
/// </summary>
internal sealed class AnthropicSqlProvider(AnthropicClient client, IOptions<AiOptions> options) : IAiSqlProvider
{
    private const string FallbackBeta = "server-side-fallback-2026-07-01";

    public async Task<string> GenerateSqlAsync(SqlGenerationRequest request, CancellationToken ct)
    {
        var system = $"""
            You translate questions about a retail chain's sales into ONE PostgreSQL SELECT query.
            Today's business date is {request.Today:yyyy-MM-dd}. "This week" means the last 7 days including today.

            {request.SchemaDescription}

            Rules:
            - Output only the SQL, no explanation and no markdown fences.
            - A single SELECT (a WITH ... SELECT is fine). Never modify data.
            - Use only the ai_* views listed above. Do not filter by outlet unless the question names one; access is already restricted.
            - Give columns short snake_case aliases. Order results meaningfully and return at most 50 rows.
            """;

        var text = await CompleteAsync(system, request.Question, 2000, ct);
        return StripFences(text);
    }

    public async Task<string> SummarizeAsync(string question, AiQueryResult result, CancellationToken ct)
    {
        var sample = JsonSerializer.Serialize(new { columns = result.Columns, rows = result.Rows.Take(30), totalRows = result.Rows.Count });
        const string system = """
            You explain query results to a busy retail manager in India.
            Answer the question in 1 to 3 short plain sentences using the data given. Use Indian Rupees (₹) for money.
            Do not mention SQL, databases or columns. If the data is empty, say no matching data was found.
            """;
        return (await CompleteAsync(system, $"Question: {question}\nData (JSON): {sample}", 1000, ct)).Trim();
    }

    private async Task<string> CompleteAsync(string system, string user, int maxTokens, CancellationToken ct)
    {
        using var timeout = CancellationTokenSource.CreateLinkedTokenSource(ct);
        timeout.CancelAfter(TimeSpan.FromSeconds(options.Value.TimeoutSeconds));

        var response = await client.Beta.Messages.Create(new MessageCreateParams
        {
            Model = options.Value.Model,
            MaxTokens = maxTokens,
            Betas = [FallbackBeta],
            Fallbacks = new Default(),
            System = system,
            Messages = [new BetaUserMessageParam { Content = user }]
        }, timeout.Token);

        if (response.StopReason == "refusal")
            throw new InvalidOperationException("The AI model declined to answer this question.");

        var builder = new StringBuilder();
        foreach (var block in response.Content)
            if (block.TryPickText(out var textBlock)) builder.Append(textBlock.Text);
        return builder.ToString();
    }

    /// <summary>Models sometimes wrap SQL in ```sql fences despite instructions; remove them.</summary>
    internal static string StripFences(string text)
    {
        var trimmed = text.Trim();
        if (!trimmed.StartsWith("```")) return trimmed;
        var firstNewLine = trimmed.IndexOf('\n');
        var lastFence = trimmed.LastIndexOf("```", StringComparison.Ordinal);
        return firstNewLine < 0 || lastFence <= firstNewLine ? trimmed.Trim('`') : trimmed[(firstNewLine + 1)..lastFence].Trim();
    }
}
