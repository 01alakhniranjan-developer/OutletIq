using System.Net.Http.Json;
using System.Text.Json;

namespace OutletIQ.IntegrationTests;

internal static class TestHelpers
{
    public static async Task<JsonElement> GetJsonAsync(this HttpClient client, string url)
    {
        var response = await client.GetAsync(url);
        response.EnsureSuccessStatusCode();
        return await response.Content.ReadFromJsonAsync<JsonElement>(ApiFactory.Json);
    }

    public static async Task<JsonElement> ReadJsonAsync(this HttpResponseMessage response) =>
        await response.Content.ReadFromJsonAsync<JsonElement>(ApiFactory.Json);

    /// <summary>The cashier's outlet (PAT01 in the demo data) and a catalog item sold there.</summary>
    public static async Task<(Guid OutletId, string OutletCode, JsonElement Item)> CashierOutletAndItemAsync(HttpClient cashier, int itemIndex = 0)
    {
        var me = await cashier.GetJsonAsync("/api/auth/me");
        var outlet = me.GetProperty("outlets")[0];
        var outletId = outlet.GetProperty("id").GetGuid();
        var catalog = await cashier.GetJsonAsync($"/api/pos/catalog?outletId={outletId}");
        return (outletId, outlet.GetProperty("code").GetString()!, catalog[itemIndex]);
    }

    public static object NewBill(Guid outletId, string billNumber, JsonElement item, decimal quantity = 1,
        DateOnly? businessDate = null, string paymentMode = "Cash", Guid? id = null) => new
    {
        id = id ?? Guid.NewGuid(),
        outletId,
        billNumber,
        businessDate = (businessDate ?? DateOnly.FromDateTime(DateTime.UtcNow.AddHours(5.5))).ToString("yyyy-MM-dd"),
        billedAt = DateTimeOffset.UtcNow,
        paymentMode,
        lines = new[]
        {
            new
            {
                itemId = item.GetProperty("itemId").GetGuid(),
                quantity,
                unitPrice = item.GetProperty("price").GetDecimal(),
                gstRate = item.GetProperty("gstRate").GetDecimal()
            }
        }
    };

    public static string UniqueBillNumber(string outletCode) => $"{outletCode}-IT-{Guid.NewGuid():N}"[..30].ToUpperInvariant();

    public static async Task<decimal> StockOfAsync(HttpClient client, Guid outletId, Guid itemId)
    {
        var stock = await client.GetJsonAsync($"/api/stock?outletId={outletId}");
        return stock.EnumerateArray().Single(s => s.GetProperty("itemId").GetGuid() == itemId).GetProperty("quantity").GetDecimal();
    }
}
