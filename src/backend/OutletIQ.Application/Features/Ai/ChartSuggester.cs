namespace OutletIQ.Application.Features.Ai;

/// <summary>
/// Picks a simple chart for a result set: one label column plus one numeric column.
/// Dates (or columns named like dates) become a line chart, anything else a bar chart.
/// No chart for single values or very long lists.
/// </summary>
public static class ChartSuggester
{
    public static ChartSpec? Suggest(AiQueryResult result)
    {
        if (result.Rows.Count < 2 || result.Rows.Count > 50 || result.Columns.Count < 2) return null;

        int? labelIndex = null;
        for (var i = 0; i < result.Columns.Count && labelIndex is null; i++)
            if (!IsNumeric(Sample(result, i))) labelIndex = i;
        var valueIndex = PickValueColumn(result);

        if (labelIndex is null || valueIndex is null) return null;

        var labelName = result.Columns[labelIndex.Value];
        var looksLikeDate = labelName.Contains("date", StringComparison.OrdinalIgnoreCase)
            || labelName.Contains("day", StringComparison.OrdinalIgnoreCase)
            || result.Rows[0][labelIndex.Value] is string s && DateOnly.TryParse(s, out _);

        return new ChartSpec(looksLikeDate ? "line" : "bar", labelName, result.Columns[valueIndex.Value]);
    }

    /// <summary>
    /// The numeric column that best represents "how much": prefer money-like names
    /// (sales, total, amount, revenue), otherwise the first numeric column.
    /// </summary>
    public static int? PickValueColumn(AiQueryResult result)
    {
        var numeric = Enumerable.Range(0, result.Columns.Count).Where(i => IsNumeric(Sample(result, i))).ToList();
        if (numeric.Count == 0) return null;
        string[] preferred = ["sales", "total", "amount", "revenue"];
        return numeric.FirstOrDefault(i => preferred.Any(p => result.Columns[i].Contains(p, StringComparison.OrdinalIgnoreCase)), numeric[0]);
    }

    private static object? Sample(AiQueryResult result, int column) =>
        result.Rows.Select(r => r[column]).FirstOrDefault(v => v is not null);

    public static bool IsNumeric(object? value) =>
        value is decimal or double or float or int or long or short;
}
