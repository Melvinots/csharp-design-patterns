using Strategy.Carts;

namespace Strategy.Discounts;

/// <summary>A Concrete Strategy: a fixed amount off, from a minimum spend.</summary>
public sealed class FixedAmountDiscount : IDiscountStrategy
{
    private readonly decimal _amount;
    private readonly decimal _minimumSpend;

    public FixedAmountDiscount(decimal amount, decimal minimumSpend)
    {
        ArgumentOutOfRangeException.ThrowIfNegativeOrZero(amount);
        ArgumentOutOfRangeException.ThrowIfNegative(minimumSpend);
        _amount = amount;
        _minimumSpend = minimumSpend;
    }

    public decimal Calculate(IReadOnlyCollection<CartItem> items)
        => items.Sum(item => item.LineTotal) >= _minimumSpend ? _amount : 0m;
}
