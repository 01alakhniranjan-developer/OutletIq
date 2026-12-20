using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;
using OutletIQ.Domain.Entities;

namespace OutletIQ.Infrastructure.Persistence.Configurations;

internal sealed class StockConfiguration : IEntityTypeConfiguration<Stock>
{
    public void Configure(EntityTypeBuilder<Stock> b)
    {
        b.ToTable("stocks");
        // One row per (outlet, item): the composite key is also what the atomic upsert targets.
        b.HasKey(s => new { s.OutletId, s.ItemId });
        b.Property(s => s.Quantity).HasPrecision(14, 3);
        b.Property(s => s.ReorderLevel).HasPrecision(14, 3);
        b.Ignore(s => s.IsLow);
        b.HasOne(s => s.Outlet).WithMany().HasForeignKey(s => s.OutletId).OnDelete(DeleteBehavior.Cascade);
        b.HasOne(s => s.Item).WithMany().HasForeignKey(s => s.ItemId).OnDelete(DeleteBehavior.Restrict);
    }
}

internal sealed class StockMovementConfiguration : IEntityTypeConfiguration<StockMovement>
{
    public void Configure(EntityTypeBuilder<StockMovement> b)
    {
        b.ToTable("stock_movements");
        b.Property(m => m.Id).ValueGeneratedNever();
        b.Property(m => m.Quantity).HasPrecision(14, 3);
        b.Property(m => m.Type).HasConversion<string>().HasMaxLength(20);
        b.Property(m => m.Reference).HasMaxLength(60);
        b.HasIndex(m => new { m.OutletId, m.CreatedAt });
        b.HasIndex(m => new { m.OutletId, m.ItemId });
        b.HasOne<Outlet>().WithMany().HasForeignKey(m => m.OutletId).OnDelete(DeleteBehavior.Cascade);
        b.HasOne(m => m.Item).WithMany().HasForeignKey(m => m.ItemId).OnDelete(DeleteBehavior.Restrict);
        b.HasOne(m => m.CreatedByUser).WithMany().HasForeignKey(m => m.CreatedBy).OnDelete(DeleteBehavior.SetNull);
    }
}

internal sealed class BillConfiguration : IEntityTypeConfiguration<Bill>
{
    public void Configure(EntityTypeBuilder<Bill> b)
    {
        b.ToTable("bills");
        // The id comes from the POS device (idempotency key), never from the database.
        b.Property(x => x.Id).ValueGeneratedNever();
        b.Property(x => x.BillNumber).HasMaxLength(40);
        b.Property(x => x.DeviceId).HasMaxLength(50);
        b.Property(x => x.VoidReason).HasMaxLength(250);
        b.Property(x => x.PaymentMode).HasConversion<string>().HasMaxLength(10);
        b.Property(x => x.Status).HasConversion<string>().HasMaxLength(15);

        // A bill number is unique per outlet. Together with the primary key this is the
        // database-level guarantee against duplicate bills.
        b.HasIndex(x => new { x.OutletId, x.BillNumber }).IsUnique();
        // Reports and day close filter by outlet + business date.
        b.HasIndex(x => new { x.OutletId, x.BusinessDate });
        b.HasIndex(x => x.BilledAt);

        b.HasOne(x => x.Outlet).WithMany().HasForeignKey(x => x.OutletId).OnDelete(DeleteBehavior.Restrict);
        b.HasOne(x => x.Cashier).WithMany().HasForeignKey(x => x.CashierId).OnDelete(DeleteBehavior.Restrict);
        b.HasOne(x => x.VoidedByUser).WithMany().HasForeignKey(x => x.VoidedBy).OnDelete(DeleteBehavior.Restrict);

        b.HasMany(x => x.Lines).WithOne().HasForeignKey(l => l.BillId).OnDelete(DeleteBehavior.Cascade);
        b.Navigation(x => x.Lines).UsePropertyAccessMode(PropertyAccessMode.Field);
    }
}

internal sealed class BillLineConfiguration : IEntityTypeConfiguration<BillLine>
{
    public void Configure(EntityTypeBuilder<BillLine> b)
    {
        b.ToTable("bill_lines");
        b.Property(l => l.Id).ValueGeneratedNever();
        b.Property(l => l.ItemName).HasMaxLength(100);
        b.Property(l => l.Quantity).HasPrecision(14, 3);
        b.Property(l => l.GstRate).HasPrecision(5, 2);
        b.HasIndex(l => l.ItemId);
        b.HasOne<Item>().WithMany().HasForeignKey(l => l.ItemId).OnDelete(DeleteBehavior.Restrict);
    }
}

internal sealed class DayCloseConfiguration : IEntityTypeConfiguration<DayClose>
{
    public void Configure(EntityTypeBuilder<DayClose> b)
    {
        b.ToTable("day_closes");
        b.Property(d => d.Id).ValueGeneratedNever();
        b.Property(d => d.Status).HasConversion<string>().HasMaxLength(15);
        b.Property(d => d.Notes).HasMaxLength(500);
        // Exactly one close per outlet per day, enforced by the database even under concurrency.
        b.HasIndex(d => new { d.OutletId, d.BusinessDate }).IsUnique();
        b.HasOne(d => d.Outlet).WithMany().HasForeignKey(d => d.OutletId).OnDelete(DeleteBehavior.Restrict);
        b.HasOne(d => d.ClosedByUser).WithMany().HasForeignKey(d => d.ClosedBy).OnDelete(DeleteBehavior.Restrict);
    }
}
