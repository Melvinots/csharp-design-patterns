using Strategy.Carts;

namespace Strategy.Discounts;

/// <summary>A Concrete Strategy: every third piece of the same product is free.</summary>
public sealed class BuyTwoGetOneFreeDiscount : IDiscountStrategy
{
    // Grouped, because the same product can be in the cart on more than one line.
    public decimal Calculate(IReadOnlyCollection<CartItem> items)
        => items
            .GroupBy(item => (item.Name, item.UnitPrice))
            .Sum(product => product.Sum(item => item.Quantity) / 3 * product.Key.UnitPrice);
}
