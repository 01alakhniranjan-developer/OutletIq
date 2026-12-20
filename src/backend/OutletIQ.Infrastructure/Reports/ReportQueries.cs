using Dapper;
using Npgsql;
using OutletIQ.Application.Features.Reports;
using OutletIQ.Domain.Enums;

namespace OutletIQ.Infrastructure.Reports;

/// <summary>
/// Report SQL with Dapper. Parameters are always passed as parameters (never string-concatenated),
/// and the outlet filter uses PostgreSQL's "= ANY(@array)" so one query works for 1 or 100 outlets.
/// The (outlet_id, business_date) index on bills serves all of these queries.
/// </summary>
internal sealed class ReportQueries(NpgsqlDataSource dataSource) : IReportQueries
{
    public async Task<SalesSummaryDto> GetSalesSummaryAsync(IReadOnlyList<Guid> outletIds, DateOnly from, DateOnly to, CancellationToken ct)
    {
        const string sql = """
            SELECT payment_mode AS PaymentMode, COUNT(*)::int AS BillCount, COALESCE(SUM(grand_total), 0) AS Amount
            FROM bills
            WHERE outlet_id = ANY(@OutletIds) AND business_date BETWEEN @From AND @To AND status = 'Completed'
            GROUP BY payment_mode
            ORDER BY Amount DESC;

            SELECT COUNT(*)::int
            FROM bills
            WHERE outlet_id = ANY(@OutletIds) AND business_date BETWEEN @From AND @To AND status = 'Voided';
            """;

        await using var connection = await dataSource.OpenConnectionAsync(ct);
        await using var grid = await connection.QueryMultipleAsync(new CommandDefinition(sql, Params(outletIds, from, to), cancellationToken: ct));
        var modes = (await grid.ReadAsync<PaymentModeRow>()).ToList();
        var voided = await grid.ReadSingleAsync<int>();

        var total = modes.Sum(m => m.Amount);
        var count = modes.Sum(m => m.BillCount);
        return new SalesSummaryDto(
            total, count,
            count == 0 ? 0 : Math.Round(total / count, 2, MidpointRounding.AwayFromZero),
            voided,
            modes.Select(m => new PaymentModeTotalDto(Enum.Parse<PaymentMode>(m.PaymentMode), m.Amount, m.BillCount)).ToList());
    }

    public async Task<IReadOnlyList<TopOutletDto>> GetTopOutletsAsync(IReadOnlyList<Guid> outletIds, DateOnly from, DateOnly to, int top, CancellationToken ct)
    {
        const string sql = """
            SELECT o.id AS OutletId, o.code AS OutletCode, o.name AS OutletName,
                   COALESCE(SUM(b.grand_total), 0) AS TotalSales, COUNT(b.id)::int AS BillCount
            FROM outlets o
            JOIN bills b ON b.outlet_id = o.id
            WHERE b.outlet_id = ANY(@OutletIds) AND b.business_date BETWEEN @From AND @To AND b.status = 'Completed'
            GROUP BY o.id, o.code, o.name
            ORDER BY TotalSales DESC
            LIMIT @Top;
            """;
        await using var connection = await dataSource.OpenConnectionAsync(ct);
        var rows = await connection.QueryAsync<TopOutletRow>(new CommandDefinition(sql,
            new { OutletIds = outletIds.ToArray(), From = from, To = to, Top = top }, cancellationToken: ct));
        return rows.Select(r => new TopOutletDto(r.OutletId, r.OutletCode, r.OutletName, r.TotalSales, r.BillCount)).ToList();
    }

    public async Task<IReadOnlyList<TopItemDto>> GetTopItemsAsync(IReadOnlyList<Guid> outletIds, DateOnly from, DateOnly to, int top, CancellationToken ct)
    {
        const string sql = """
            SELECT i.id AS ItemId, i.name AS ItemName,
                   SUM(l.quantity) AS Quantity, SUM(l.line_total) AS TotalSales
            FROM bill_lines l
            JOIN bills b ON b.id = l.bill_id
            JOIN items i ON i.id = l.item_id
            WHERE b.outlet_id = ANY(@OutletIds) AND b.business_date BETWEEN @From AND @To AND b.status = 'Completed'
            GROUP BY i.id, i.name
            ORDER BY TotalSales DESC
            LIMIT @Top;
            """;
        await using var connection = await dataSource.OpenConnectionAsync(ct);
        var rows = await connection.QueryAsync<TopItemRow>(new CommandDefinition(sql,
            new { OutletIds = outletIds.ToArray(), From = from, To = to, Top = top }, cancellationToken: ct));
        return rows.Select(r => new TopItemDto(r.ItemId, r.ItemName, r.Quantity, r.TotalSales)).ToList();
    }

    public async Task<IReadOnlyList<DailySalesDto>> GetDailySalesAsync(IReadOnlyList<Guid> outletIds, DateOnly from, DateOnly to, CancellationToken ct)
    {
        const string sql = """
            SELECT business_date AS BusinessDate, SUM(grand_total) AS TotalSales
            FROM bills
            WHERE outlet_id = ANY(@OutletIds) AND business_date BETWEEN @From AND @To AND status = 'Completed'
            GROUP BY business_date
            ORDER BY business_date;
            """;
        await using var connection = await dataSource.OpenConnectionAsync(ct);
        var rows = await connection.QueryAsync<DailyRow>(new CommandDefinition(sql, Params(outletIds, from, to), cancellationToken: ct));
        return rows.Select(r => new DailySalesDto(DateOnly.FromDateTime(r.BusinessDate), r.TotalSales)).ToList();
    }

    private static object Params(IReadOnlyList<Guid> outletIds, DateOnly from, DateOnly to) =>
        new { OutletIds = outletIds.ToArray(), From = from, To = to };

    // Small row classes keep Dapper's mapping simple and explicit (text → enum, date → DateOnly
    // conversions happen in C# above).
    private sealed class PaymentModeRow { public string PaymentMode { get; set; } = ""; public int BillCount { get; set; } public decimal Amount { get; set; } }
    private sealed class TopOutletRow { public Guid OutletId { get; set; } public string OutletCode { get; set; } = ""; public string OutletName { get; set; } = ""; public decimal TotalSales { get; set; } public int BillCount { get; set; } }
    private sealed class TopItemRow { public Guid ItemId { get; set; } public string ItemName { get; set; } = ""; public decimal Quantity { get; set; } public decimal TotalSales { get; set; } }
    private sealed class DailyRow { public DateTime BusinessDate { get; set; } public decimal TotalSales { get; set; } }
}
