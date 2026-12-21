using OutletIQ.Application.Common.Models;
using OutletIQ.Application.Features.Bills;
using OutletIQ.Application.Features.Users;
using OutletIQ.Domain.Enums;

namespace OutletIQ.UnitTests.Application;

public class ValidatorTests
{
    private static SyncBillDto Bill() => new(Guid.NewGuid(), Guid.NewGuid(), "PAT01-1", new DateOnly(2026, 12, 20),
        DateTimeOffset.UtcNow, PaymentMode.Cash, [new SyncBillLineDto(Guid.NewGuid(), 1, 10, 5)]);

    [Fact]
    public void Sync_accepts_up_to_200_bills_and_rejects_more()
    {
        var validator = new SyncBillsRequestValidator();
        Assert.True(validator.Validate(new SyncBillsRequest("D1", Enumerable.Range(0, 200).Select(_ => Bill()).ToList())).IsValid);
        Assert.False(validator.Validate(new SyncBillsRequest("D1", Enumerable.Range(0, 201).Select(_ => Bill()).ToList())).IsValid);
    }

    [Fact]
    public void Sync_requires_a_bill_id() =>
        Assert.False(new SyncBillsRequestValidator().Validate(new SyncBillsRequest("D1", [Bill() with { Id = Guid.Empty }])).IsValid);

    [Theory]
    [InlineData(Role.Cashier, 1, true)]
    [InlineData(Role.Cashier, 2, false)]
    [InlineData(Role.OutletManager, 0, false)]
    [InlineData(Role.AreaManager, 3, true)]
    [InlineData(Role.AreaManager, 0, false)]
    [InlineData(Role.Admin, 0, true)]
    public void Users_need_the_right_number_of_outlets_for_their_role(Role role, int outlets, bool valid)
    {
        var request = new CreateUserRequest("new.user", "New User", "Strong@123", role,
            Enumerable.Range(0, outlets).Select(_ => Guid.NewGuid()).ToList());
        Assert.Equal(valid, new CreateUserRequestValidator().Validate(request).IsValid);
    }

    [Theory]
    [InlineData("short1A")]
    [InlineData("alllowercase1")]
    [InlineData("NoDigitsHere")]
    public void Weak_passwords_are_rejected(string password) =>
        Assert.False(new CreateUserRequestValidator().Validate(
            new CreateUserRequest("u", "U", password, Role.Admin, [])).IsValid);

    [Theory]
    [InlineData(null, null, 1, 20)]
    [InlineData(0, 0, 1, 1)]
    [InlineData(3, 500, 3, 100)]
    public void Paging_is_clamped(int? page, int? size, int expectedPage, int expectedSize) =>
        Assert.Equal((expectedPage, expectedSize), Paging.Normalize(page, size));
}
