using FluentValidation;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;
using OutletIQ.Application.Common;
using OutletIQ.Application.Common.Security;
using OutletIQ.Application.Features.Ai;
using OutletIQ.Application.Features.Audit;
using OutletIQ.Application.Features.Auth;
using OutletIQ.Application.Features.Bills;
using OutletIQ.Application.Features.Catalog;
using OutletIQ.Application.Features.DayClose;
using OutletIQ.Application.Features.Outlets;
using OutletIQ.Application.Features.Pos;
using OutletIQ.Application.Features.Prices;
using OutletIQ.Application.Features.Reports;
using OutletIQ.Application.Features.Stock;
using OutletIQ.Application.Features.Users;

namespace OutletIQ.Application;

public static class DependencyInjection
{
    public static IServiceCollection AddApplication(this IServiceCollection services, IConfiguration configuration)
    {
        services.AddValidatorsFromAssembly(typeof(DependencyInjection).Assembly);

        services.Configure<BusinessOptions>(configuration.GetSection(BusinessOptions.SectionName));
        services.Configure<DayCloseOptions>(configuration.GetSection(DayCloseOptions.SectionName));
        services.Configure<ReportCacheOptions>(configuration.GetSection(ReportCacheOptions.SectionName));

        services.AddSingleton(TimeProvider.System);
        services.AddSingleton<IBusinessClock, BusinessClock>();

        // Scoped = one instance per HTTP request, same lifetime as the DbContext they use.
        services.AddScoped<IOutletScope, OutletScope>();
        services.AddScoped<IAuditWriter, AuditWriter>();
        services.AddScoped<IAuthService, AuthService>();
        services.AddScoped<IOutletService, OutletService>();
        services.AddScoped<ICatalogService, CatalogService>();
        services.AddScoped<IPriceService, PriceService>();
        services.AddScoped<IPosService, PosService>();
        services.AddScoped<IBillSyncService, BillSyncService>();
        services.AddScoped<IBillService, BillService>();
        services.AddScoped<IStockService, StockService>();
        services.AddScoped<IDayCloseService, DayCloseService>();
        services.AddScoped<IReportService, ReportService>();
        services.AddScoped<IAiAssistantService, AiAssistantService>();
        services.AddScoped<IAuditService, AuditService>();
        services.AddScoped<IUserService, UserService>();
        return services;
    }
}
