using Strategy.Carts;
using Strategy.Discounts;
using Strategy.Tests.Fakes;

namespace Strategy.Tests.Carts;

public sealed class ShoppingCartTests
{
    private readonly ShoppingCart _cart = new();

    public ShoppingCartTests()
    {
        _cart.Add(new CartItem("T-Shirt", 400m, quantity: 3));
        _cart.Add(new CartItem("Socks", 100m, quantity: 2));
    }

    // ---------- Using a strategy

    [Fact]
    public void NewCart_HasNoDiscount()
    {
        AssertAmounts(subtotal: 1400m, discount: 0m, total: 1400m);
    }

    [Fact]
    public void DiscountThatOnlyExistsInTests_WorksWithoutChangingTheCart()
    {
        var discount = new FakeDiscount(5m);

        _cart.ApplyDiscount(discount);

        AssertAmounts(subtotal: 1400m, discount: 5m, total: 1395m);
        Assert.Equal(["T-Shirt", "Socks"], discount.ReceivedItems.Select(item => item.Name));
    }

    [Fact]
    public void ApplyDiscount_ReplacesThePreviousOne()
    {
        _cart.ApplyDiscount(new PercentageDiscount(10m));
        AssertAmounts(subtotal: 1400m, discount: 140m, total: 1260m);

        _cart.ApplyDiscount(new BuyTwoGetOneFreeDiscount());
        AssertAmounts(subtotal: 1400m, discount: 400m, total: 1000m);

        _cart.ApplyDiscount(new NoDiscount());
        AssertAmounts(subtotal: 1400m, discount: 0m, total: 1400m);
    }

    [Fact]
    public void Discount_IncludesItemsAddedLater()
    {
        _cart.ApplyDiscount(new PercentageDiscount(10m));

        _cart.Add(new CartItem("Cap", 100m, quantity: 1));

        AssertAmounts(subtotal: 1500m, discount: 150m, total: 1350m);
    }

    // ---------- Rules for every discount

    [Fact]
    public void Discount_IsNeverMoreThanTheSubtotal()
    {
        _cart.ApplyDiscount(new FakeDiscount(1400.01m));

        AssertAmounts(subtotal: 1400m, discount: 1400m, total: 0m);
    }

    [Theory]
    [InlineData(0.124, 0.12)]
    [InlineData(0.125, 0.13)] // the .NET default (banker's rounding) would give 0.12
    public void Discount_IsRoundedToCents(decimal calculated, decimal expected)
    {
        _cart.ApplyDiscount(new FakeDiscount(calculated));

        Assert.Equal(expected, _cart.Discount);
    }

    [Fact]
    public void NegativeDiscount_Throws_InsteadOfRaisingThePrice()
    {
        _cart.ApplyDiscount(new FakeDiscount(-0.01m));

        Assert.Throws<InvalidOperationException>(() => _cart.Total);
    }

    // ---------- Input rules

    [Fact]
    public void NullDiscount_IsRejected_AndTheOldOneStays()
    {
        _cart.ApplyDiscount(new FakeDiscount(5m));

        Assert.Throws<ArgumentNullException>(() => _cart.ApplyDiscount(null!));

        Assert.Equal(5m, _cart.Discount);
    }

    [Fact]
    public void NullItem_IsRejected()
    {
        Assert.Throws<ArgumentNullException>(() => _cart.Add(null!));
    }

    [Fact]
    public void CartItem_RejectsInvalidValues()
    {
        Assert.ThrowsAny<ArgumentException>(() => new CartItem(" ", 1m, 1));
        Assert.Throws<ArgumentOutOfRangeException>("unitPrice", () => new CartItem("Socks", -0.01m, 1));
        Assert.Throws<ArgumentOutOfRangeException>("quantity", () => new CartItem("Socks", 1m, 0));
    }

    private void AssertAmounts(decimal subtotal, decimal discount, decimal total)
    {
        Assert.Equal(subtotal, _cart.Subtotal);
        Assert.Equal(discount, _cart.Discount);
        Assert.Equal(total, _cart.Total);
    }
}
