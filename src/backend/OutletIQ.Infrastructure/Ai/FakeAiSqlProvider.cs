using System.Globalization;
using OutletIQ.Application.Features.Ai;

namespace OutletIQ.Infrastructure.Ai;

/// <summary>
/// A deterministic stand-in for a language model, used in local development and tests.
/// It recognises a handful of common questions by keywords and returns hand-written SQL
/// against the ai_* views. It lets the whole AI pipeline (guard → scoped execution → answer → chart)
/// run with no API key and no network.
/// </summary>
internal sealed class FakeAiSqlProvider : IAiSqlProvider
{
    public Task<string> GenerateSqlAsync(SqlGenerationRequest request, CancellationToken ct)
    {
        var q = request.Question.ToLowerInvariant();
        var today = request.Today;
        var from = q switch
        {
            _ when q.Contains("today") => today,
            _ when q.Contains("yesterday") => today.AddDays(-1),
            _ when q.Contains("month") || q.Contains("30 days") => today.AddDays(-29),
            _ => today.AddDays(-6) // default: the last 7 days
        };
        var to = q.Contains("yesterday") ? today.AddDays(-1) : today;
        var range = $"business_date BETWEEN DATE '{from:yyyy-MM-dd}' AND DATE '{to:yyyy-MM-dd}'";
        var top = ExtractNumber(q) ?? 5;

        string sql;
        if (q.Contains("low") && q.Contains("stock"))
        {
            sql = """
                SELECT outlet_code, item_name, quantity, reorder_level
                FROM ai_stock WHERE is_low ORDER BY quantity - reorder_level, outlet_code
                """;
        }
        else if (q.Contains("payment"))
        {
            sql = $"""
                SELECT payment_mode, SUM(grand_total) AS total_sales, COUNT(*) AS bills
                FROM ai_bills WHERE status = 'Completed' AND {range}
                GROUP BY payment_mode ORDER BY total_sales DESC
                """;
        }
        else if (q.Contains("item") || q.Contains("product") || q.Contains("selling"))
        {
            sql = $"""
                SELECT item_name, SUM(quantity) AS quantity_sold, SUM(line_total) AS total_sales
                FROM ai_bill_lines WHERE bill_status = 'Completed' AND {range}
                GROUP BY item_name ORDER BY total_sales DESC LIMIT {top}
                """;
        }
        else if (q.Contains("outlet") || q.Contains("store") || q.Contains("branch"))
        {
            sql = $"""
                SELECT outlet_code, outlet_name, SUM(grand_total) AS total_sales, COUNT(*) AS bills
                FROM ai_bills WHERE status = 'Completed' AND {range}
                GROUP BY outlet_code, outlet_name ORDER BY total_sales DESC LIMIT {top}
                """;
        }
        else if (q.Contains("mismatch") || q.Contains("day close") || q.Contains("cash short"))
        {
            sql = """
                SELECT outlet_code, business_date, expected_cash, counted_cash, difference
                FROM ai_day_closes WHERE status = 'Mismatch' ORDER BY business_date DESC LIMIT 20
                """;
        }
        else if (q.Contains("daily") || q.Contains("trend") || q.Contains("each day") || q.Contains("per day"))
        {
            sql = $"""
                SELECT business_date, SUM(grand_total) AS total_sales
                FROM ai_bills WHERE status = 'Completed' AND {range}
                GROUP BY business_date ORDER BY business_date
                """;
        }
        else
        {
            sql = $"""
                SELECT SUM(grand_total) AS total_sales, COUNT(*) AS bills, ROUND(AVG(grand_total), 2) AS average_bill
                FROM ai_bills WHERE status = 'Completed' AND {range}
                """;
        }

        return Task.FromResult(sql);
    }

    public Task<string> SummarizeAsync(string question, AiQueryResult result, CancellationToken ct)
    {
        if (result.Rows.Count == 0)
            return Task.FromResult("I found no matching data for that question.");

        if (result.Rows.Count == 1)
        {
            var parts = result.Columns.Select((c, i) => $"{Humanize(c)}: {Format(c, result.Rows[0][i])}");
            return Task.FromResult(string.Join(", ", parts) + ".");
        }

        // Several rows: name the row with the biggest value in the most "money-like" column.
        var valueIndex = ChartSuggester.PickValueColumn(result);
        if (valueIndex is not { } v)
            return Task.FromResult($"I found {result.Rows.Count} rows.");

        var best = result.Rows.MaxBy(r => Convert.ToDecimal(r[v] ?? 0m))!;
        var label = string.Join(" ", best.Where((value, i) => i != v && value is string).Take(2));
        var column = result.Columns[v];
        return Task.FromResult(
            $"I found {result.Rows.Count} rows. The highest {Humanize(column).ToLowerInvariant()} is {Format(column, best[v])} ({label}).");
    }

    private static int? ExtractNumber(string q)
    {
        foreach (var token in q.Split(' ', StringSplitOptions.RemoveEmptyEntries))
            if (int.TryParse(token, out var n) && n is > 0 and <= 50) return n;
        return null;
    }

    private static string Humanize(string column) =>
        CultureInfo.InvariantCulture.TextInfo.ToTitleCase(column.Replace('_', ' '));

    private static string Format(string column, object? value) => value switch
    {
        null => "none",
        decimal d when column.Contains("sales") || column.Contains("cash") || column.Contains("bill") && !column.Equals("bills")
            => d.ToString("C", CultureInfo.GetCultureInfo("en-IN")),
        decimal d => d.ToString("N2", CultureInfo.GetCultureInfo("en-IN")),
        _ => value.ToString() ?? ""
    };
}
