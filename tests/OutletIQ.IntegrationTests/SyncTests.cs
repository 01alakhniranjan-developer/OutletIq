using System.Net;
using System.Net.Http.Json;
using static OutletIQ.IntegrationTests.TestHelpers;

namespace OutletIQ.IntegrationTests;

[Collection(ApiCollection.Name)]
public class SyncTests(ApiFactory api)
{
    [Fact]
    public async Task Retrying_the_same_bill_never_creates_a_duplicate()
    {
        var cashier = await api.CashierAsync();
        var (outletId, code, item) = await CashierOutletAndItemAsync(cashier);
        var itemId = item.GetProperty("itemId").GetGuid();
        var stockBefore = await StockOfAsync(cashier, outletId, itemId);
        var bill = NewBill(outletId, UniqueBillNumber(code), item, quantity: 3);

        var first = await (await cashier.PostAsJsonAsync("/api/sync/bills", new { deviceId = "it", bills = new[] { bill } })).ReadJsonAsync();
        var second = await (await cashier.PostAsJsonAsync("/api/sync/bills", new { deviceId = "it", bills = new[] { bill } })).ReadJsonAsync();

        Assert.Equal("Created", first.GetProperty("results")[0].GetProperty("status").GetString());
        Assert.Equal("Duplicate", second.GetProperty("results")[0].GetProperty("status").GetString());
        Assert.Equal(stockBefore - 3, await StockOfAsync(cashier, outletId, itemId)); // stock moved once
    }

    [Fact]
    public async Task Parallel_uploads_of_the_same_bill_save_it_exactly_once()
    {
        var cashier = await api.CashierAsync();
        var (outletId, code, item) = await CashierOutletAndItemAsync(cashier, itemIndex: 1);
        var itemId = item.GetProperty("itemId").GetGuid();
        var stockBefore = await StockOfAsync(cashier, outletId, itemId);
        var bill = NewBill(outletId, UniqueBillNumber(code), item, quantity: 1);

        // Simulates a device whose retry fires while the first request is still running.
        var responses = await Task.WhenAll(Enumerable.Range(0, 6).Select(async _ =>
        {
            var client = await api.CashierAsync();
            return await (await client.PostAsJsonAsync("/api/sync/bills", new { deviceId = "it", bills = new[] { bill } })).ReadJsonAsync();
        }));

        var statuses = responses.Select(r => r.GetProperty("results")[0].GetProperty("status").GetString()).ToList();
        Assert.Equal(1, statuses.Count(s => s == "Created"));
        Assert.Equal(5, statuses.Count(s => s == "Duplicate"));
        Assert.Equal(stockBefore - 1, await StockOfAsync(cashier, outletId, itemId));
    }

    [Fact]
    public async Task One_bad_bill_does_not_block_the_good_ones()
    {
        var cashier = await api.CashierAsync();
        var (outletId, code, item) = await CashierOutletAndItemAsync(cashier);
        var takenNumber = UniqueBillNumber(code);

        var good = NewBill(outletId, takenNumber, item);
        var sameNumberDifferentBill = NewBill(outletId, takenNumber, item);
        var otherOutlet = (await (await api.AdminAsync()).GetJsonAsync("/api/outlets"))
            .EnumerateArray().First(o => o.GetProperty("id").GetGuid() != outletId).GetProperty("id").GetGuid();
        var notMyOutlet = NewBill(otherOutlet, UniqueBillNumber("X"), item);

        var response = await cashier.PostAsJsonAsync("/api/sync/bills",
            new { deviceId = "it", bills = new[] { good, sameNumberDifferentBill, notMyOutlet } });
        var results = (await response.ReadJsonAsync()).GetProperty("results");

        Assert.Equal(HttpStatusCode.OK, response.StatusCode);
        Assert.Equal("Created", results[0].GetProperty("status").GetString());
        Assert.Equal("Rejected", results[1].GetProperty("status").GetString());
        Assert.Equal("Rejected", results[2].GetProperty("status").GetString());
    }

    [Fact]
    public async Task More_than_200_bills_in_one_call_is_a_validation_error()
    {
        var cashier = await api.CashierAsync();
        var (outletId, code, item) = await CashierOutletAndItemAsync(cashier);
        var bills = Enumerable.Range(0, 201).Select(_ => NewBill(outletId, UniqueBillNumber(code), item)).ToArray();

        var response = await cashier.PostAsJsonAsync("/api/sync/bills", new { deviceId = "it", bills });

        Assert.Equal(HttpStatusCode.BadRequest, response.StatusCode);
        Assert.True((await response.ReadJsonAsync()).TryGetProperty("errors", out _));
    }
}
