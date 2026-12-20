using System.Net;
using System.Net.Http.Json;
using static OutletIQ.IntegrationTests.TestHelpers;

namespace OutletIQ.IntegrationTests;

[Collection(ApiCollection.Name)]
public class BillAndDayCloseTests(ApiFactory api)
{
    [Fact]
    public async Task Void_puts_stock_back_and_writes_an_audit_entry()
    {
        var cashier = await api.CashierAsync();
        var manager = await api.ManagerAsync();
        var (outletId, code, item) = await CashierOutletAndItemAsync(cashier, itemIndex: 2);
        var itemId = item.GetProperty("itemId").GetGuid();
        var billId = Guid.NewGuid();
        await cashier.PostAsJsonAsync("/api/sync/bills",
            new { deviceId = "it", bills = new[] { NewBill(outletId, UniqueBillNumber(code), item, 2, id: billId) } });
        var stockAfterSale = await StockOfAsync(cashier, outletId, itemId);

        Assert.Equal(HttpStatusCode.Forbidden,
            (await cashier.PostAsJsonAsync($"/api/bills/{billId}/void", new { reason = "x" })).StatusCode);

        var voided = await (await manager.PostAsJsonAsync($"/api/bills/{billId}/void", new { reason = "Wrong item" })).ReadJsonAsync();
        Assert.Equal("Voided", voided.GetProperty("status").GetString());
        Assert.Equal("Wrong item", voided.GetProperty("voidReason").GetString());
        Assert.Equal(stockAfterSale + 2, await StockOfAsync(cashier, outletId, itemId));

        Assert.Equal(HttpStatusCode.Conflict,
            (await manager.PostAsJsonAsync($"/api/bills/{billId}/void", new { reason = "again" })).StatusCode);

        var audit = await (await api.AdminAsync()).GetJsonAsync("/api/audit?entityName=Bill&pageSize=100");
        Assert.Contains(audit.GetProperty("items").EnumerateArray(),
            a => a.GetProperty("entityId").GetString() == billId.ToString() && a.GetProperty("action").GetString() == "Voided");
    }

    [Fact]
    public async Task Day_close_flags_mismatch_blocks_a_second_close_and_marks_late_bills()
    {
        var manager = await api.ManagerAsync();
        var (outletId, code, item) = await CashierOutletAndItemAsync(manager);
        var date = DateOnly.FromDateTime(DateTime.UtcNow.AddHours(5.5)).AddDays(-30); // a day with no seed data

        var cashBill = Guid.NewGuid();
        await manager.PostAsJsonAsync("/api/sync/bills", new
        {
            deviceId = "it",
            bills = new[] { NewBill(outletId, UniqueBillNumber(code), item, 10, date, id: cashBill), NewBill(outletId, UniqueBillNumber(code), item, 1, date, "Upi") }
        });

        var preview = await manager.GetJsonAsync($"/api/day-close/preview?outletId={outletId}&businessDate={date:yyyy-MM-dd}");
        var expectedCash = preview.GetProperty("expectedCash").GetDecimal();
        Assert.Equal(2, preview.GetProperty("billCount").GetInt32());
        Assert.True(preview.GetProperty("upiSales").GetDecimal() > 0);

        var close = await manager.PostAsJsonAsync("/api/day-close",
            new { outletId, businessDate = date.ToString("yyyy-MM-dd"), countedCash = expectedCash - 50, notes = "short" });
        var closed = await close.ReadJsonAsync();
        Assert.Equal(HttpStatusCode.Created, close.StatusCode);
        Assert.Equal("Mismatch", closed.GetProperty("status").GetString());
        Assert.Equal(-50m, closed.GetProperty("difference").GetDecimal());

        Assert.Equal(HttpStatusCode.Conflict, (await manager.PostAsJsonAsync("/api/day-close",
            new { outletId, businessDate = date.ToString("yyyy-MM-dd"), countedCash = expectedCash })).StatusCode);

        // Bills of a closed day cannot be voided...
        Assert.Equal(HttpStatusCode.Conflict,
            (await manager.PostAsJsonAsync($"/api/bills/{cashBill}/void", new { reason = "late" })).StatusCode);

        // ...but an offline bill arriving late is still saved, flagged as a late entry.
        var lateId = Guid.NewGuid();
        var late = await (await manager.PostAsJsonAsync("/api/sync/bills",
            new { deviceId = "it", bills = new[] { NewBill(outletId, UniqueBillNumber(code), item, 1, date, id: lateId) } })).ReadJsonAsync();
        Assert.Equal("Created", late.GetProperty("results")[0].GetProperty("status").GetString());
        Assert.True((await manager.GetJsonAsync($"/api/bills/{lateId}")).GetProperty("isLateEntry").GetBoolean());
    }

    [Fact]
    public async Task Future_days_cannot_be_closed()
    {
        var manager = await api.ManagerAsync();
        var (outletId, _, _) = await CashierOutletAndItemAsync(manager);
        var tomorrow = DateOnly.FromDateTime(DateTime.UtcNow.AddHours(5.5)).AddDays(1);

        var response = await manager.PostAsJsonAsync("/api/day-close",
            new { outletId, businessDate = tomorrow.ToString("yyyy-MM-dd"), countedCash = 0 });

        Assert.Equal(HttpStatusCode.Conflict, response.StatusCode);
    }
}
