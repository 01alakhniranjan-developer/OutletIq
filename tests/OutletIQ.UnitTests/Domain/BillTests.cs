using OutletIQ.Domain.Common;
using OutletIQ.Domain.Entities;
using OutletIQ.Domain.Enums;

namespace OutletIQ.UnitTests.Domain;

public class BillTests
{
    private static readonly Guid Outlet = Guid.NewGuid();
    private static readonly Guid Cashier = Guid.NewGuid();
    private static readonly DateTimeOffset Now = new(2026, 12, 20, 10, 0, 0, TimeSpan.Zero);

    private static Bill CreateBill(params BillLineInput[] lines) =>
        Bill.Create(Guid.NewGuid(), Outlet, "pat01-261220-d1-0001", new DateOnly(2026, 12, 20), Now,
            PaymentMode.Cash, Cashier, "D1", lines, Now);

    [Fact]
    public void Create_calculates_gst_per_line_and_totals()
    {
        var bill = CreateBill(
            new BillLineInput(Guid.NewGuid(), "Masala Chai", 3, 20m, 5m),   // 60.00 + 3.00 GST
            new BillLineInput(Guid.NewGuid(), "Soft Drink", 1, 40m, 40m));  // 40.00 + 16.00 GST

        Assert.Equal(100.00m, bill.SubTotal);
        Assert.Equal(19.00m, bill.TaxTotal);
        Assert.Equal(119.00m, bill.GrandTotal);
        Assert.Equal(BillStatus.Completed, bill.Status);
        Assert.Equal("PAT01-261220-D1-0001", bill.BillNumber); // normalised to upper case
    }

    [Fact]
    public void Create_rounds_half_away_from_zero_per_line()
    {
        // 0.5 * 2.25 = 1.125 taxable → 1.13; GST 5% of 1.13 = 0.0565 → 0.06
        var bill = CreateBill(new BillLineInput(Guid.NewGuid(), "Tea", 0.5m, 2.25m, 5m));

        Assert.Equal(1.13m, bill.SubTotal);
        Assert.Equal(0.06m, bill.TaxTotal);
        Assert.Equal(1.19m, bill.GrandTotal);
    }

    [Fact]
    public void Create_stores_billed_at_in_utc_without_changing_the_instant()
    {
        var ist = new DateTimeOffset(2026, 12, 20, 9, 30, 0, TimeSpan.FromHours(5.5));
        var bill = Bill.Create(Guid.NewGuid(), Outlet, "B-1", new DateOnly(2026, 12, 20), ist, PaymentMode.Upi, Cashier, "D1",
            [new BillLineInput(Guid.NewGuid(), "Tea", 1, 10, 5)], Now);

        Assert.Equal(TimeSpan.Zero, bill.BilledAt.Offset);
        Assert.Equal(ist, bill.BilledAt);
    }

    [Fact]
    public void Create_without_lines_is_rejected() =>
        Assert.Throws<DomainException>(() => CreateBill());

    [Theory]
    [InlineData(0)]
    [InlineData(-1)]
    public void Create_with_non_positive_quantity_is_rejected(decimal quantity) =>
        Assert.Throws<DomainException>(() => CreateBill(new BillLineInput(Guid.NewGuid(), "Tea", quantity, 10, 5)));

    [Fact]
    public void Create_with_unknown_gst_slab_is_rejected() =>
        Assert.Throws<DomainException>(() => CreateBill(new BillLineInput(Guid.NewGuid(), "Tea", 1, 10, 7)));

    [Fact]
    public void Void_keeps_the_bill_and_records_who_when_and_why()
    {
        var bill = CreateBill(new BillLineInput(Guid.NewGuid(), "Tea", 1, 10, 5));
        var manager = Guid.NewGuid();

        bill.Void(manager, "  Customer left  ", Now.AddMinutes(3));

        Assert.Equal(BillStatus.Voided, bill.Status);
        Assert.Equal(manager, bill.VoidedBy);
        Assert.Equal(Now.AddMinutes(3), bill.VoidedAt);
        Assert.Equal("Customer left", bill.VoidReason);
        Assert.Equal(10.50m, bill.GrandTotal); // amounts are untouched, only the status changes
    }

    [Fact]
    public void Void_twice_is_rejected()
    {
        var bill = CreateBill(new BillLineInput(Guid.NewGuid(), "Tea", 1, 10, 5));
        bill.Void(Guid.NewGuid(), "first", Now);

        Assert.Throws<DomainException>(() => bill.Void(Guid.NewGuid(), "second", Now));
    }

    [Fact]
    public void Void_without_reason_is_rejected()
    {
        var bill = CreateBill(new BillLineInput(Guid.NewGuid(), "Tea", 1, 10, 5));
        Assert.Throws<DomainException>(() => bill.Void(Guid.NewGuid(), " ", Now));
    }
}
