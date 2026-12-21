using Microsoft.EntityFrameworkCore;
using OutletIQ.Application.Common.Interfaces;
using OutletIQ.Domain.Entities;

namespace OutletIQ.Infrastructure.Persistence;

/// <summary>
/// EF Core unit of work. Table/column names are snake_case (PostgreSQL convention) through
/// EFCore.NamingConventions, and all mapping details live in the Configurations folder.
/// </summary>
public sealed class AppDbContext(DbContextOptions<AppDbContext> options) : DbContext(options), IAppDbContext
{
    public DbSet<Outlet> Outlets => Set<Outlet>();
    public DbSet<Category> Categories => Set<Category>();
    public DbSet<Item> Items => Set<Item>();
    public DbSet<OutletItemPrice> OutletItemPrices => Set<OutletItemPrice>();
    public DbSet<Stock> Stocks => Set<Stock>();
    public DbSet<StockMovement> StockMovements => Set<StockMovement>();
    public DbSet<Bill> Bills => Set<Bill>();
    public DbSet<BillLine> BillLines => Set<BillLine>();
    public DbSet<DayClose> DayCloses => Set<DayClose>();
    public DbSet<User> Users => Set<User>();
    public DbSet<UserOutlet> UserOutlets => Set<UserOutlet>();
    public DbSet<AuditLog> AuditLogs => Set<AuditLog>();
    public DbSet<AiQueryLog> AiQueryLogs => Set<AiQueryLog>();

    protected override void OnModelCreating(ModelBuilder modelBuilder)
    {
        modelBuilder.ApplyConfigurationsFromAssembly(typeof(AppDbContext).Assembly);
    }

    protected override void ConfigureConventions(ModelConfigurationBuilder configurationBuilder)
    {
        // Money by default; quantities override this to 3 decimals in their configurations.
        configurationBuilder.Properties<decimal>().HavePrecision(18, 2);
        configurationBuilder.Properties<DateTimeOffset>().HaveConversion<UtcDateTimeOffsetConverter>();
    }
}
