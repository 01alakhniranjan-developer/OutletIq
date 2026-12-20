using Anthropic;
using Dapper;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Options;
using Npgsql;
using OutletIQ.Application.Common.Interfaces;
using OutletIQ.Application.Features.Ai;
using OutletIQ.Application.Features.Reports;
using OutletIQ.Infrastructure.Ai;
using OutletIQ.Infrastructure.Persistence;
using OutletIQ.Infrastructure.Persistence.Seed;
using OutletIQ.Infrastructure.Reports;
using OutletIQ.Infrastructure.Security;

namespace OutletIQ.Infrastructure;

public static class DependencyInjection
{
    public static IServiceCollection AddInfrastructure(this IServiceCollection services, IConfiguration configuration)
    {
        var connectionString = configuration.GetConnectionString("Postgres")
            ?? throw new InvalidOperationException("Connection string 'Postgres' is not configured.");

        // One NpgsqlDataSource (connection pool) shared by EF Core and Dapper.
        services.AddSingleton(_ => new NpgsqlDataSourceBuilder(connectionString).Build());
        services.AddDbContext<AppDbContext>((sp, options) => options
            .UseNpgsql(sp.GetRequiredService<NpgsqlDataSource>(),
                npgsql => npgsql.MigrationsHistoryTable("__ef_migrations_history"))
            .UseSnakeCaseNamingConvention());
        services.AddScoped<IAppDbContext>(sp => sp.GetRequiredService<AppDbContext>());
        services.AddScoped<IStockLedger, StockLedger>();
        services.AddScoped<DbInitializer>();

        SqlMapper.AddTypeHandler(new DateOnlyTypeHandler());
        services.AddScoped<IReportQueries, ReportQueries>();

        // Redis when configured, otherwise an in-process cache (handy for local runs and tests).
        var redis = configuration.GetConnectionString("Redis");
        if (string.IsNullOrWhiteSpace(redis))
            services.AddDistributedMemoryCache();
        else
            services.AddStackExchangeRedisCache(o =>
            {
                o.Configuration = redis;
                o.InstanceName = "outletiq:";
            });

        services.Configure<JwtOptions>(configuration.GetSection(JwtOptions.SectionName));
        services.AddSingleton<ITokenService, JwtTokenService>();
        services.AddSingleton<IPasswordHasher, PasswordHasherAdapter>();

        AddAi(services, configuration);

        services.AddHealthChecks()
            .AddCheck<PostgresHealthCheck>("postgres")
            .AddCheck<CacheHealthCheck>("cache");

        return services;
    }

    private static void AddAi(IServiceCollection services, IConfiguration configuration)
    {
        var section = configuration.GetSection(AiOptions.SectionName);
        services.Configure<AiOptions>(section);
        services.AddScoped<IAiQueryExecutor, AiQueryExecutor>();

        var ai = section.Get<AiOptions>() ?? new AiOptions();
        switch (ai.Provider.Trim().ToLowerInvariant())
        {
            case "fake":
                services.AddSingleton<IAiSqlProvider, FakeAiSqlProvider>();
                break;
            case "anthropic":
                // Fail fast at startup instead of on the first question.
                if (string.IsNullOrWhiteSpace(ai.ApiKey))
                    throw new InvalidOperationException("Ai:Provider is 'Anthropic' but Ai:ApiKey is empty. Set the Ai__ApiKey environment variable.");
                services.AddSingleton(sp => new AnthropicClient { ApiKey = sp.GetRequiredService<IOptions<AiOptions>>().Value.ApiKey });
                services.AddSingleton<IAiSqlProvider, AnthropicSqlProvider>();
                break;
            default:
                throw new InvalidOperationException($"Unknown Ai:Provider '{ai.Provider}'. Use 'Fake' or 'Anthropic'.");
        }
    }
}
