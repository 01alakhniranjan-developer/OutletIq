using System.Net.Http.Headers;
using System.Net.Http.Json;
using System.Text.Json;
using System.Text.Json.Serialization;
using Microsoft.AspNetCore.Hosting;
using Microsoft.AspNetCore.Mvc.Testing;
using Testcontainers.PostgreSql;

namespace OutletIQ.IntegrationTests;

/// <summary>
/// Starts a real PostgreSQL in Docker (Testcontainers) and the real API in memory
/// (WebApplicationFactory). Migrations and demo data run exactly as in production startup,
/// so these tests exercise real SQL: unique indexes, the stock upsert, the AI views and role.
/// Redis is left out on purpose: the API falls back to an in-memory cache.
/// </summary>
public sealed class ApiFactory : WebApplicationFactory<Program>, IAsyncLifetime
{
    private readonly PostgreSqlContainer _postgres = new PostgreSqlBuilder("postgres:17-alpine")
        .WithDatabase("outletiq_tests")
        .Build();

    public static readonly JsonSerializerOptions Json = new(JsonSerializerDefaults.Web)
    {
        Converters = { new JsonStringEnumConverter() }
    };

    public async Task InitializeAsync()
    {
        await _postgres.StartAsync();
        // Program.cs reads configuration while building the host, so set it before the host is created.
        Environment.SetEnvironmentVariable("ConnectionStrings__Postgres", _postgres.GetConnectionString());
        Environment.SetEnvironmentVariable("ConnectionStrings__Redis", "");
        Environment.SetEnvironmentVariable("Jwt__Key", "integration-tests-signing-key-0123456789-abcdef");
        Environment.SetEnvironmentVariable("Database__MigrateOnStartup", "true");
        Environment.SetEnvironmentVariable("Database__SeedDemoData", "true");
        Environment.SetEnvironmentVariable("Ai__Provider", "Fake");
        Environment.SetEnvironmentVariable("RateLimits__AiPerMinute", "1000");
        Environment.SetEnvironmentVariable("RateLimits__LoginPerMinute", "1000");
        _ = Server; // build the host now: runs migrations + seed once for all tests
    }

    protected override void ConfigureWebHost(IWebHostBuilder builder) => builder.UseEnvironment("Testing");

    public new async Task DisposeAsync()
    {
        await base.DisposeAsync();
        await _postgres.DisposeAsync();
    }

    /// <summary>An HttpClient signed in as one of the seeded demo users.</summary>
    public async Task<HttpClient> ClientForAsync(string userName, string password)
    {
        var client = CreateClient();
        var response = await client.PostAsJsonAsync("/api/auth/login", new { userName, password });
        response.EnsureSuccessStatusCode();
        var login = await response.Content.ReadFromJsonAsync<JsonElement>(Json);
        client.DefaultRequestHeaders.Authorization =
            new AuthenticationHeaderValue("Bearer", login.GetProperty("accessToken").GetString());
        return client;
    }

    public Task<HttpClient> AdminAsync() => ClientForAsync("admin", "Admin@123");
    public Task<HttpClient> AreaManagerAsync() => ClientForAsync("area.manager", "Area@123");
    public Task<HttpClient> ManagerAsync() => ClientForAsync("manager.pat01", "Manager@123");
    public Task<HttpClient> CashierAsync() => ClientForAsync("cashier.pat01", "Cashier@123");
}

[CollectionDefinition(Name)]
public sealed class ApiCollection : ICollectionFixture<ApiFactory>
{
    public const string Name = "api";
}
