using Strategy.Carts;
using Strategy.Discounts;

namespace Strategy.Tests.Discounts;

/// <summary>Each strategy is tested on its own, without a cart.</summary>
public sealed class DiscountTests
{
    private static readonly CartItem[] Items =
    [
        new("T-Shirt", 400m, quantity: 3),
        new("Socks", 100m, quantity: 2)
    ];

    [Fact]
    public void NoDiscount_IsZero()
    {
        Assert.Equal(0m, new NoDiscount().Calculate(Items));
    }

    [Theory]
    [InlineData(10, 140)]
    [InlineData(100, 1400)]
    public void Percentage_IsTakenFromTheWholeCart(decimal percent, decimal expected)
    {
        Assert.Equal(expected, new PercentageDiscount(percent).Calculate(Items));
    }

    [Theory]
    [InlineData(1399.99, 200)]
    [InlineData(1400, 200)] // exactly the minimum is enough
    [InlineData(1400.01, 0)]
    public void FixedAmount_NeedsTheMinimumSpend(decimal minimumSpend, decimal expected)
    {
        Assert.Equal(expected, new FixedAmountDiscount(200m, minimumSpend).Calculate(Items));
    }

    [Theory]
    [InlineData(1, 0)]
    [InlineData(2, 0)]
    [InlineData(3, 1)]
    [InlineData(5, 1)]
    [InlineData(6, 2)]
    public void BuyTwoGetOneFree_EveryThirdPieceIsFree(int quantity, int freePieces)
    {
        var items = new[] { new CartItem("Socks", 100m, quantity) };

        Assert.Equal(freePieces * 100m, new BuyTwoGetOneFreeDiscount().Calculate(items));
    }

    [Fact]
    public void BuyTwoGetOneFree_DoesNotMixProducts()
    {
        CartItem[] items = [new("Socks", 100m, 2), new("Cap", 100m, 1)];

        Assert.Equal(0m, new BuyTwoGetOneFreeDiscount().Calculate(items));
    }

    [Fact]
    public void BuyTwoGetOneFree_CountsTheSameProductOnSeveralLines()
    {
        CartItem[] items = [new("Socks", 100m, 2), new("Socks", 100m, 1)];

        Assert.Equal(100m, new BuyTwoGetOneFreeDiscount().Calculate(items));
    }

    [Fact]
    public void EveryDiscount_IsZeroForAnEmptyCart()
    {
        Assert.Equal(0m, new PercentageDiscount(10m).Calculate([]));
        Assert.Equal(0m, new FixedAmountDiscount(200m, minimumSpend: 1m).Calculate([]));
        Assert.Equal(0m, new BuyTwoGetOneFreeDiscount().Calculate([]));
    }

    // ---------- Input rules

    [Theory]
    [InlineData(-1)]
    [InlineData(0)]
    [InlineData(100.01)]
    public void Percentage_MustBeAboveZeroAndAtMostOneHundred(decimal percent)
    {
        Assert.Throws<ArgumentOutOfRangeException>(() => new PercentageDiscount(percent));
    }

    [Fact]
    public void FixedAmount_RejectsInvalidValues()
    {
        Assert.Throws<ArgumentOutOfRangeException>("amount", () => new FixedAmountDiscount(0m, 0m));
        Assert.Throws<ArgumentOutOfRangeException>("minimumSpend", () => new FixedAmountDiscount(1m, -1m));
    }
}
