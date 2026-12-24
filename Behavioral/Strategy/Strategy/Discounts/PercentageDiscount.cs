using Strategy.Carts;

namespace Strategy.Discounts;

/// <summary>A Concrete Strategy: a percentage off everything.</summary>
public sealed class PercentageDiscount : IDiscountStrategy
{
    private readonly decimal _percent;

    public PercentageDiscount(decimal percent)
    {
        ArgumentOutOfRangeException.ThrowIfNegativeOrZero(percent);
        ArgumentOutOfRangeException.ThrowIfGreaterThan(percent, 100m);
        _percent = percent;
    }

    public decimal Calculate(IReadOnlyCollection<CartItem> items)
        => items.Sum(item => item.LineTotal) * _percent / 100m;
}
