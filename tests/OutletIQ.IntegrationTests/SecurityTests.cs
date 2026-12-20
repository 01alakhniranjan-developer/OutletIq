using System.Net;
using System.Net.Http.Json;
using Microsoft.Extensions.DependencyInjection;
using Npgsql;
using OutletIQ.Application.Features.Ai;
using static OutletIQ.IntegrationTests.TestHelpers;

namespace OutletIQ.IntegrationTests;

[Collection(ApiCollection.Name)]
public class SecurityTests(ApiFactory api)
{
    [Fact]
    public async Task Health_is_public_everything_else_needs_a_token()
    {
        var anonymous = api.CreateClient();
        Assert.Equal(HttpStatusCode.OK, (await anonymous.GetAsync("/health")).StatusCode);
        Assert.Equal(HttpStatusCode.Unauthorized, (await anonymous.GetAsync("/api/outlets")).StatusCode);
        Assert.Equal(HttpStatusCode.Unauthorized,
            (await anonymous.PostAsJsonAsync("/api/auth/login", new { userName = "admin", password = "wrong" })).StatusCode);
    }

    [Theory]
    [InlineData("/api/reports/sales-summary")]
    [InlineData("/api/audit")]
    [InlineData("/api/users")]
    public async Task Cashier_cannot_reach_head_office_endpoints(string url) =>
        Assert.Equal(HttpStatusCode.Forbidden, (await (await api.CashierAsync()).GetAsync(url)).StatusCode);

    [Fact]
    public async Task Area_manager_reports_only_include_their_outlets()
    {
        var area = await api.AreaManagerAsync();
        var myCodes = (await area.GetJsonAsync("/api/auth/me")).GetProperty("outlets").EnumerateArray()
            .Select(o => o.GetProperty("code").GetString()).ToHashSet();

        var top = await area.GetJsonAsync("/api/reports/top-outlets?top=50");

        Assert.NotEmpty(top.EnumerateArray());
        Assert.All(top.EnumerateArray(), o => Assert.Contains(o.GetProperty("outletCode").GetString(), myCodes));
    }

    [Fact]
    public async Task Bills_of_other_outlets_look_like_they_do_not_exist()
    {
        var admin = await api.AdminAsync();
        var cashier = await api.CashierAsync();
        var (myOutlet, _, _) = await CashierOutletAndItemAsync(cashier);
        var someoneElsesBill = (await admin.GetJsonAsync("/api/bills?pageSize=100")).GetProperty("items").EnumerateArray()
            .First(b => b.GetProperty("outletId").GetGuid() != myOutlet).GetProperty("id").GetGuid();

        Assert.Equal(HttpStatusCode.NotFound, (await cashier.GetAsync($"/api/bills/{someoneElsesBill}")).StatusCode);
    }

    [Fact]
    public async Task Ai_queries_cannot_read_base_tables()
    {
        using var scope = api.Services.CreateScope();
        var executor = scope.ServiceProvider.GetRequiredService<IAiQueryExecutor>();

        // Even if malicious SQL got past the guard, the reader role has no rights on base tables.
        var ex = await Assert.ThrowsAsync<PostgresException>(() =>
            executor.ExecuteAsync("SELECT user_name, password_hash FROM users", [Guid.NewGuid()], CancellationToken.None));
        Assert.Equal(PostgresErrorCodes.InsufficientPrivilege, ex.SqlState);
    }

    [Fact]
    public async Task Ai_queries_cannot_write_even_through_a_view()
    {
        using var scope = api.Services.CreateScope();
        var executor = scope.ServiceProvider.GetRequiredService<IAiQueryExecutor>();

        await Assert.ThrowsAsync<PostgresException>(() =>
            executor.ExecuteAsync("WITH x AS (DELETE FROM bills RETURNING id) SELECT * FROM x", [Guid.NewGuid()], CancellationToken.None));
    }

    [Fact]
    public async Task Ai_views_only_show_the_outlets_in_scope()
    {
        var cashier = await api.CashierAsync();
        var (myOutlet, _, _) = await CashierOutletAndItemAsync(cashier);
        using var scope = api.Services.CreateScope();
        var executor = scope.ServiceProvider.GetRequiredService<IAiQueryExecutor>();

        var scoped = await executor.ExecuteAsync("SELECT COUNT(DISTINCT outlet_id) AS outlets FROM ai_bills", [myOutlet], CancellationToken.None);
        var none = await executor.ExecuteAsync("SELECT COUNT(*) AS bills FROM ai_bills", [], CancellationToken.None);

        Assert.Equal(1L, scoped.Rows[0][0]);
        Assert.Equal(0L, none.Rows[0][0]);
    }

    [Fact]
    public async Task Manager_gets_an_ai_answer_for_their_outlet_only()
    {
        var manager = await api.ManagerAsync();
        var (_, myCode, _) = await CashierOutletAndItemAsync(manager);

        var response = await manager.PostAsJsonAsync("/api/ai/ask", new { question = "Which outlets sold the most in the last 7 days?" });
        var answer = await response.ReadJsonAsync();

        Assert.Equal(HttpStatusCode.OK, response.StatusCode);
        Assert.False(string.IsNullOrWhiteSpace(answer.GetProperty("answer").GetString()));
        Assert.All(answer.GetProperty("rows").EnumerateArray(), row => Assert.Equal(myCode, row[0].GetString()));
    }
}
