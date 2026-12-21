using OutletIQ.Application.Features.Ai;

namespace OutletIQ.UnitTests.Application;

public class ChartSuggesterTests
{
    [Fact]
    public void Label_plus_money_column_gives_a_bar_chart_on_the_sales_column()
    {
        var result = new AiQueryResult(["item_name", "quantity_sold", "total_sales"],
            [["Tea", 10m, 210m], ["Coffee", 4m, 168m]]);

        var chart = ChartSuggester.Suggest(result);

        Assert.NotNull(chart);
        Assert.Equal("bar", chart.Type);
        Assert.Equal("item_name", chart.LabelColumn);
        Assert.Equal("total_sales", chart.ValueColumn); // preferred over the first numeric column
    }

    [Fact]
    public void Dates_give_a_line_chart()
    {
        var result = new AiQueryResult(["business_date", "total_sales"],
            [["2026-12-19", 100m], ["2026-12-20", 120m]]);

        Assert.Equal("line", ChartSuggester.Suggest(result)?.Type);
    }

    [Fact]
    public void Single_row_or_only_numbers_gives_no_chart()
    {
        Assert.Null(ChartSuggester.Suggest(new AiQueryResult(["total_sales"], [[100m], [200m]])));
        Assert.Null(ChartSuggester.Suggest(new AiQueryResult(["outlet", "total_sales"], [["PAT01", 100m]])));
    }
}
