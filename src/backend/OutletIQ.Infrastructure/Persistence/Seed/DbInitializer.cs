using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Logging;
using OutletIQ.Application.Common;
using OutletIQ.Application.Common.Interfaces;

namespace OutletIQ.Infrastructure.Persistence.Seed;

/// <summary>
/// Applies EF Core migrations and (optionally) loads demo data at startup.
/// Fine for development and demos. In a real production pipeline migrations run as a
/// separate deployment step (an EF migration bundle or a SQL script) before the new app starts.
/// </summary>
public sealed class DbInitializer(
    AppDbContext db,
    IPasswordHasher passwordHasher,
    IBusinessClock businessClock,
    TimeProvider clock,
    ILogger<DbInitializer> logger)
{
    public async Task InitializeAsync(bool migrate, bool seed, CancellationToken ct = default)
    {
        if (migrate)
        {
            logger.LogInformation("Applying database migrations...");
            await db.Database.MigrateAsync(ct);
        }

        if (seed && !await db.Outlets.AnyAsync(ct))
        {
            logger.LogInformation("Empty database: loading demo data...");
            await new DemoDataSeeder(db, passwordHasher, businessClock, clock).SeedAsync(ct);
            logger.LogInformation("Demo data loaded.");
        }
    }
}
