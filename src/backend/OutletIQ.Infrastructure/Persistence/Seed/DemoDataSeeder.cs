using OutletIQ.Application.Common;
using OutletIQ.Application.Common.Interfaces;
using OutletIQ.Domain.Entities;
using OutletIQ.Domain.Enums;

namespace OutletIQ.Infrastructure.Persistence.Seed;

/// <summary>
/// Demo data for a chain of tea/snack outlets: 8 outlets, 15 items, 4 demo users and
/// about two weeks of sales with day closes, so every screen and report has something to show.
/// A fixed random seed makes the data the same on every run.
/// The demo passwords are documented in the README and are for local demos only.
/// </summary>
internal sealed class DemoDataSeeder(AppDbContext db, IPasswordHasher hasher, IBusinessClock businessClock, TimeProvider clock)
{
    private readonly Random _random = new(42);

    public async Task SeedAsync(CancellationToken ct)
    {
        var now = clock.GetUtcNow();
        var today = businessClock.Today;

        var outlets = new[]
        {
            new Outlet("PAT01", "Patna Junction", "Patna", "Bihar"),
            new Outlet("PAT02", "Boring Road", "Patna", "Bihar"),
            new Outlet("GAY01", "Gaya Station", "Gaya", "Bihar"),
            new Outlet("RAN01", "Ranchi Main Road", "Ranchi", "Jharkhand"),
            new Outlet("KOL01", "Park Street", "Kolkata", "Bengal"),
            new Outlet("KOL02", "Salt Lake Sector V", "Kolkata", "Bengal"),
            new Outlet("DEL01", "Connaught Place", "New Delhi", "North"),
            new Outlet("LKO01", "Hazratganj", "Lucknow", "North")
        };
        db.Outlets.AddRange(outlets);

        var categories = new[] { "Tea", "Coffee", "Snacks", "Bakery", "Beverages" }
            .ToDictionary(n => n, n => new Category(n));
        db.Categories.AddRange(categories.Values);

        // (sku, name, category, GST %, unit, base price excluding GST)
        var catalog = new (string Sku, string Name, string Category, decimal Gst, string Unit, decimal Price)[]
        {
            ("TEA-MASALA", "Masala Chai", "Tea", 5, "cup", 20),
            ("TEA-ADRAK", "Adrak Chai", "Tea", 5, "cup", 20),
            ("TEA-LEMON", "Lemon Tea", "Tea", 5, "cup", 25),
            ("TEA-KULHAD", "Kulhad Chai", "Tea", 5, "cup", 30),
            ("COF-FILTER", "Filter Coffee", "Coffee", 5, "cup", 35),
            ("COF-COLD", "Cold Coffee", "Coffee", 5, "glass", 80),
            ("SNK-SAMOSA", "Samosa", "Snacks", 5, "pc", 15),
            ("SNK-KACHORI", "Kachori", "Snacks", 5, "pc", 15),
            ("SNK-SANDWICH", "Veg Sandwich", "Snacks", 5, "pc", 60),
            ("SNK-MAGGI", "Masala Maggi", "Snacks", 5, "plate", 50),
            ("BAK-RUSK", "Rusk Pack", "Bakery", 5, "pack", 40),
            ("BAK-CAKE", "Plum Cake Slice", "Bakery", 5, "pc", 45),
            ("BAK-COOKIE", "Butter Cookies", "Bakery", 5, "pack", 30),
            ("BEV-WATER", "Water Bottle 1L", "Beverages", 5, "bottle", 20),
            ("BEV-COLA", "Soft Drink Can", "Beverages", 40, "can", 40)
        };
        var items = catalog.Select(c => (Item: new Item(c.Sku, c.Name, categories[c.Category].Id, c.Gst, c.Unit), c.Price)).ToList();
        db.Items.AddRange(items.Select(i => i.Item));

        foreach (var outlet in outlets)
        {
            // Metro outlets charge a little more.
            var factor = outlet.Area is "Bengal" or "North" ? 1.2m : 1.0m;
            foreach (var (item, price) in items)
            {
                db.OutletItemPrices.Add(new OutletItemPrice(outlet.Id, item.Id, Math.Round(price * factor), now));
                // A few rows start below their reorder level so low-stock alerts have data.
                var quantity = _random.Next(0, 10) == 0 ? _random.Next(0, 15) : _random.Next(40, 250);
                db.Stocks.Add(new Stock(outlet.Id, item.Id, quantity, 20));
            }
        }

        var admin = CreateUser("admin", "Head Office Admin", Role.Admin, "Admin@123", []);
        var area = CreateUser("area.manager", "Bihar & Jharkhand Area Manager", Role.AreaManager, "Area@123",
            outlets.Where(o => o.Area is "Bihar" or "Jharkhand").Select(o => o.Id));
        var manager = CreateUser("manager.pat01", "PAT01 Outlet Manager", Role.OutletManager, "Manager@123", [outlets[0].Id]);
        var cashier = CreateUser("cashier.pat01", "PAT01 Cashier", Role.Cashier, "Cashier@123", [outlets[0].Id]);
        db.Users.AddRange(admin, area, manager, cashier);

        await db.SaveChangesAsync(ct);
        db.ChangeTracker.Clear();

        await SeedSalesHistoryAsync(outlets, items, cashier.Id, manager.Id, today, ct);
    }

    private User CreateUser(string userName, string fullName, Role role, string password, IEnumerable<Guid> outletIds)
    {
        var user = new User(userName, fullName, role);
        user.SetPasswordHash(hasher.Hash(user, password));
        user.AssignOutlets(outletIds);
        return user;
    }

    /// <summary>14 days of bills per outlet (today included), with day closes for every finished day except yesterday.</summary>
    private async Task SeedSalesHistoryAsync(Outlet[] outlets, List<(Item Item, decimal Price)> items,
        Guid cashierId, Guid managerId, DateOnly today, CancellationToken ct)
    {
        var ist = TimeSpan.FromHours(5.5);
        foreach (var outlet in outlets)
        {
            var factor = outlet.Area is "Bengal" or "North" ? 1.2m : 1.0m;
            for (var dayOffset = 13; dayOffset >= 0; dayOffset--)
            {
                var date = today.AddDays(-dayOffset);
                var billsToday = dayOffset == 0 ? _random.Next(5, 12) : _random.Next(18, 40);
                var cashTotal = 0m;
                var total = 0m;
                var count = 0;

                for (var seq = 1; seq <= billsToday; seq++)
                {
                    var lines = Enumerable.Range(0, _random.Next(1, 5))
                        .Select(_ => items[_random.Next(items.Count)])
                        .DistinctBy(i => i.Item.Id)
                        .Select(i => new BillLineInput(i.Item.Id, i.Item.Name, _random.Next(1, 4), Math.Round(i.Price * factor), i.Item.GstRate))
                        .ToList();
                    var mode = _random.Next(10) switch { < 4 => PaymentMode.Cash, < 8 => PaymentMode.Upi, _ => PaymentMode.Card };
                    var billedAt = new DateTimeOffset(date.ToDateTime(new TimeOnly(8, 0)), ist).AddMinutes(_random.Next(0, 13 * 60));
                    // Today's bills must not be in the future: keep them between midnight and now.
                    if (dayOffset == 0)
                    {
                        var midnight = new DateTimeOffset(date.ToDateTime(TimeOnly.MinValue), ist);
                        var span = Math.Max(1, (int)(clock.GetUtcNow() - midnight).TotalMinutes);
                        billedAt = midnight.AddMinutes(_random.Next(0, span));
                    }

                    var bill = Bill.Create(Guid.NewGuid(), outlet.Id, $"{outlet.Code}-{date:yyMMdd}-S1-{seq:0000}",
                        date, billedAt, mode, cashierId, "seed", lines, billedAt);
                    db.Bills.Add(bill);

                    // One bill in roughly 40 gets voided, to show the audit trail.
                    if (_random.Next(40) == 0)
                    {
                        bill.Void(managerId, "Customer cancelled order", billedAt.AddMinutes(5));
                        continue;
                    }

                    count++;
                    total += bill.GrandTotal;
                    if (mode == PaymentMode.Cash) cashTotal += bill.GrandTotal;
                }

                // Close every finished day except yesterday, so the Day Close screen has a day to close.
                if (dayOffset >= 2)
                {
                    // Mostly exact counts; sometimes a small shortage to demo the mismatch flag.
                    var counted = _random.Next(6) == 0 ? cashTotal - _random.Next(20, 200) : cashTotal;
                    db.DayCloses.Add(DayClose.Create(outlet.Id, date, count, total, cashTotal, Math.Max(0, counted), 1m,
                        counted == cashTotal ? null : "Cash short at counter", managerId,
                        new DateTimeOffset(date.ToDateTime(new TimeOnly(22, 30)), ist)));
                }
            }
            await db.SaveChangesAsync(ct);
            db.ChangeTracker.Clear();
        }
    }
}
