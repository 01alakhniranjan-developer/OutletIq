using OutletIQ.Domain.Common;
using OutletIQ.Domain.Entities;
using OutletIQ.Domain.Enums;

namespace OutletIQ.UnitTests.Domain;

public class MasterDataTests
{
    [Theory]
    [InlineData(0)]
    [InlineData(5)]
    [InlineData(18)]
    [InlineData(40)]
    public void Item_accepts_current_gst_slabs(decimal rate) =>
        Assert.Equal(rate, new Item("tea-1", "Tea", Guid.NewGuid(), rate, "cup").GstRate);

    [Theory]
    [InlineData(12)] // removed in the September 2025 rationalisation
    [InlineData(28)]
    [InlineData(3)]
    public void Item_rejects_other_rates(decimal rate) =>
        Assert.Throws<DomainException>(() => new Item("tea-1", "Tea", Guid.NewGuid(), rate, "cup"));

    [Fact]
    public void Outlet_code_and_sku_are_normalised()
    {
        Assert.Equal("PAT01", new Outlet(" pat01 ", "Patna", "Patna", "Bihar").Code);
        Assert.Equal("TEA-1", new Item(" tea-1", "Tea", Guid.NewGuid(), 5, "cup").Sku);
    }

    [Fact]
    public void Price_cannot_be_negative() =>
        Assert.Throws<DomainException>(() => new OutletItemPrice(Guid.NewGuid(), Guid.NewGuid(), -1, DateTimeOffset.UtcNow));

    [Fact]
    public void Stock_is_low_at_or_below_reorder_level()
    {
        Assert.True(new Stock(Guid.NewGuid(), Guid.NewGuid(), 20, 20).IsLow);
        Assert.False(new Stock(Guid.NewGuid(), Guid.NewGuid(), 21, 20).IsLow);
    }

    [Fact]
    public void User_assignment_removes_duplicate_outlets()
    {
        var user = new User("Cashier.One", "Cashier One", Role.Cashier);
        var outlet = Guid.NewGuid();
        user.AssignOutlets([outlet, outlet]);

        Assert.Single(user.Outlets);
        Assert.Equal("cashier.one", user.UserName);
    }
}
