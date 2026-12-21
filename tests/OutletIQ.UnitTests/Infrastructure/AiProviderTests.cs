using OutletIQ.Application.Features.Ai;
using OutletIQ.Infrastructure.Ai;

namespace OutletIQ.UnitTests.Infrastructure;

public class AiProviderTests
{
    [Theory]
    [InlineData("Top 5 items this week")]
    [InlineData("Sales by payment mode today")]
    [InlineData("Which outlets sold the most in the last 7 days")]
    [InlineData("Daily sales for the last 7 days")]
    [InlineData("Which items are low on stock")]
    [InlineData("Show day close mismatches")]
    [InlineData("How much did we sell yesterday?")]
    public async Task Fake_provider_sql_always_passes_the_guard(string question)
    {
        var sql = await new FakeAiSqlProvider().GenerateSqlAsync(
            new SqlGenerationRequest(question, AiSchema.Description, new DateOnly(2026, 12, 20)), CancellationToken.None);

        Assert.StartsWith("SELECT", SqlGuard.Validate(sql), StringComparison.OrdinalIgnoreCase);
        Assert.Contains("ai_", sql);
    }

    [Fact]
    public async Task Fake_summary_names_the_row_with_the_highest_sales()
    {
        var result = new AiQueryResult(["outlet_code", "total_sales"], [["PAT01", 100m], ["KOL01", 300m]]);
        var answer = await new FakeAiSqlProvider().SummarizeAsync("which outlet", result, CancellationToken.None);

        Assert.Contains("KOL01", answer);
        Assert.Contains("300", answer);
    }

    [Theory]
    [InlineData("SELECT 1", "SELECT 1")]
    [InlineData("```sql\nSELECT 1\n```", "SELECT 1")]
    [InlineData("```\nSELECT 2\n```\n", "SELECT 2")]
    public void Code_fences_from_the_model_are_removed(string raw, string expected) =>
        Assert.Equal(expected, AnthropicSqlProvider.StripFences(raw));
}
