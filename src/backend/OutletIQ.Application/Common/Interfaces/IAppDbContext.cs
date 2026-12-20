using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Infrastructure;
using OutletIQ.Domain.Entities;

namespace OutletIQ.Application.Common.Interfaces;

/// <summary>
/// The application layer talks to the database through this interface.
/// Exposing DbSet keeps LINQ queries simple; the concrete DbContext (mapping, PostgreSQL)
/// lives in Infrastructure. This is the pragmatic flavour of Clean Architecture
/// (no extra repository layer on top of EF Core, which already is a unit of work + repositories).
/// </summary>
public interface IAppDbContext
{
    DbSet<Outlet> Outlets { get; }
    DbSet<Category> Categories { get; }
    DbSet<Item> Items { get; }
    DbSet<OutletItemPrice> OutletItemPrices { get; }
    DbSet<Stock> Stocks { get; }
    DbSet<StockMovement> StockMovements { get; }
    DbSet<Bill> Bills { get; }
    DbSet<BillLine> BillLines { get; }
    DbSet<DayClose> DayCloses { get; }
    DbSet<User> Users { get; }
    DbSet<UserOutlet> UserOutlets { get; }
    DbSet<AuditLog> AuditLogs { get; }
    DbSet<AiQueryLog> AiQueryLogs { get; }

    DatabaseFacade Database { get; }
    Microsoft.EntityFrameworkCore.ChangeTracking.ChangeTracker ChangeTracker { get; }

    Task<int> SaveChangesAsync(CancellationToken cancellationToken = default);
}
