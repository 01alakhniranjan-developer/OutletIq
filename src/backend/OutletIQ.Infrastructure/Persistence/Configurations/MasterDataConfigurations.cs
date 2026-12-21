using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;
using OutletIQ.Domain.Entities;

namespace OutletIQ.Infrastructure.Persistence.Configurations;

internal sealed class OutletConfiguration : IEntityTypeConfiguration<Outlet>
{
    public void Configure(EntityTypeBuilder<Outlet> b)
    {
        b.ToTable("outlets");
        b.Property(o => o.Id).ValueGeneratedNever();
        b.Property(o => o.Code).HasMaxLength(10);
        b.Property(o => o.Name).HasMaxLength(100);
        b.Property(o => o.City).HasMaxLength(60);
        b.Property(o => o.Area).HasMaxLength(60);
        b.HasIndex(o => o.Code).IsUnique();
    }
}

internal sealed class CategoryConfiguration : IEntityTypeConfiguration<Category>
{
    public void Configure(EntityTypeBuilder<Category> b)
    {
        b.ToTable("categories");
        b.Property(c => c.Id).ValueGeneratedNever();
        b.Property(c => c.Name).HasMaxLength(60);
        b.HasIndex(c => c.Name).IsUnique();
    }
}

internal sealed class ItemConfiguration : IEntityTypeConfiguration<Item>
{
    public void Configure(EntityTypeBuilder<Item> b)
    {
        b.ToTable("items");
        b.Property(i => i.Id).ValueGeneratedNever();
        b.Property(i => i.Sku).HasMaxLength(30);
        b.Property(i => i.Name).HasMaxLength(100);
        b.Property(i => i.Unit).HasMaxLength(20);
        b.Property(i => i.GstRate).HasPrecision(5, 2);
        b.HasIndex(i => i.Sku).IsUnique();
        b.HasOne(i => i.Category).WithMany().HasForeignKey(i => i.CategoryId).OnDelete(DeleteBehavior.Restrict);
    }
}

internal sealed class OutletItemPriceConfiguration : IEntityTypeConfiguration<OutletItemPrice>
{
    public void Configure(EntityTypeBuilder<OutletItemPrice> b)
    {
        b.ToTable("outlet_item_prices");
        b.HasKey(p => new { p.OutletId, p.ItemId });
        b.HasOne<Outlet>().WithMany().HasForeignKey(p => p.OutletId).OnDelete(DeleteBehavior.Cascade);
        b.HasOne(p => p.Item).WithMany().HasForeignKey(p => p.ItemId).OnDelete(DeleteBehavior.Restrict);
    }
}

internal sealed class UserConfiguration : IEntityTypeConfiguration<User>
{
    public void Configure(EntityTypeBuilder<User> b)
    {
        b.ToTable("users");
        b.Property(u => u.Id).ValueGeneratedNever();
        b.Property(u => u.UserName).HasMaxLength(50);
        b.Property(u => u.FullName).HasMaxLength(100);
        b.Property(u => u.PasswordHash).HasMaxLength(500);
        // Enums are stored as text: readable in SQL, safe if enum numbers are ever reordered.
        b.Property(u => u.Role).HasConversion<string>().HasMaxLength(20);
        b.HasIndex(u => u.UserName).IsUnique();

        b.HasMany(u => u.Outlets).WithOne().HasForeignKey(o => o.UserId).OnDelete(DeleteBehavior.Cascade);
        b.Navigation(u => u.Outlets).UsePropertyAccessMode(PropertyAccessMode.Field);
    }
}

internal sealed class UserOutletConfiguration : IEntityTypeConfiguration<UserOutlet>
{
    public void Configure(EntityTypeBuilder<UserOutlet> b)
    {
        b.ToTable("user_outlets");
        b.HasKey(u => new { u.UserId, u.OutletId });
        b.HasOne(u => u.Outlet).WithMany().HasForeignKey(u => u.OutletId).OnDelete(DeleteBehavior.Cascade);
    }
}

internal sealed class AuditLogConfiguration : IEntityTypeConfiguration<AuditLog>
{
    public void Configure(EntityTypeBuilder<AuditLog> b)
    {
        b.ToTable("audit_logs");
        b.Property(a => a.Id).ValueGeneratedNever();
        b.Property(a => a.EntityName).HasMaxLength(50);
        b.Property(a => a.EntityId).HasMaxLength(100);
        b.Property(a => a.Action).HasMaxLength(50);
        b.Property(a => a.UserName).HasMaxLength(50);
        b.Property(a => a.Details).HasColumnType("jsonb");
        b.HasIndex(a => a.Timestamp);
        b.HasIndex(a => new { a.EntityName, a.Timestamp });
    }
}

internal sealed class AiQueryLogConfiguration : IEntityTypeConfiguration<AiQueryLog>
{
    public void Configure(EntityTypeBuilder<AiQueryLog> b)
    {
        b.ToTable("ai_query_logs");
        b.Property(a => a.Id).ValueGeneratedNever();
        b.Property(a => a.Question).HasMaxLength(500);
        b.Property(a => a.GeneratedSql).HasMaxLength(8000);
        b.Property(a => a.Error).HasMaxLength(500);
        b.HasIndex(a => a.CreatedAt);
    }
}
