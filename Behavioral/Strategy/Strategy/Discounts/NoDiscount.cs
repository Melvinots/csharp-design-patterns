using Strategy.Carts;

namespace Strategy.Discounts;

/// <summary>A Concrete Strategy that does nothing. With it, the cart always has a strategy and never checks for null.</summary>
public sealed class NoDiscount : IDiscountStrategy
{
    public decimal Calculate(IReadOnlyCollection<CartItem> items) => 0m;
}
