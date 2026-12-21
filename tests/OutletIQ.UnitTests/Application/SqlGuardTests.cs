using OutletIQ.Application.Common.Exceptions;
using OutletIQ.Application.Features.Ai;

namespace OutletIQ.UnitTests.Application;

public class SqlGuardTests
{
    [Theory]
    [InlineData("SELECT outlet_code, SUM(grand_total) FROM ai_bills GROUP BY outlet_code")]
    [InlineData("select * from ai_stock where is_low;")]
    [InlineData("WITH t AS (SELECT item_name, SUM(line_total) s FROM ai_bill_lines GROUP BY item_name) SELECT * FROM t ORDER BY s DESC")]
    [InlineData("SELECT 'it''s; -- not a comment' AS note FROM ai_outlets")] // tricky text is inside a string literal
    [InlineData("SELECT payment_mode, COUNT(*) FROM ai_bills WHERE business_date >= DATE '2026-12-01' GROUP BY payment_mode OFFSET 0")]
    public void Allows_plain_selects(string sql) =>
        Assert.False(string.IsNullOrWhiteSpace(SqlGuard.Validate(sql)));

    [Fact]
    public void Removes_the_trailing_semicolon() =>
        Assert.Equal("SELECT 1 FROM ai_outlets", SqlGuard.Validate("  SELECT 1 FROM ai_outlets;  "));

    [Theory]
    [InlineData("")]
    [InlineData("DELETE FROM bills")]
    [InlineData("UPDATE stocks SET quantity = 0")]
    [InlineData("SELECT 1; DROP TABLE bills")]
    [InlineData("SELECT 1 -- hidden")]
    [InlineData("SELECT /* hidden */ 1")]
    [InlineData("SELECT * INTO copy_of_bills FROM ai_bills")]
    [InlineData("SELECT set_config('app.allowed_outlets', '', true)")]
    [InlineData("SELECT \"set_config\"('app.allowed_outlets', '', true)")] // quoted identifier trick
    [InlineData("SELECT pg_sleep(60)")]
    [InlineData("SELECT * FROM pg_catalog.pg_tables")]
    [InlineData("SELECT * FROM information_schema.tables")]
    [InlineData("SELECT $$text$$")]
    [InlineData("SELECT * FROM ai_bills FOR UPDATE")]
    [InlineData("WITH x AS (DELETE FROM bills RETURNING *) SELECT * FROM x")]
    [InlineData("EXPLAIN ANALYZE SELECT 1")]
    [InlineData("SET ROLE postgres")]
    public void Blocks_anything_that_is_not_a_single_read_only_select(string sql) =>
        Assert.Throws<BadRequestException>(() => SqlGuard.Validate(sql));

    [Fact]
    public void Blocks_very_long_queries() =>
        Assert.Throws<BadRequestException>(() => SqlGuard.Validate("SELECT " + new string('1', SqlGuard.MaxLength)));
}
