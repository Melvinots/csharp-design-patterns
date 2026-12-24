using Strategy.Discounts;

namespace Strategy.Carts;

/// <summary>
/// The Context: uses a discount strategy without knowing which one it has.
/// Rules that apply to every discount (rounding, never below zero) live here, once.
/// </summary>
public sealed class ShoppingCart
{
    private readonly List<CartItem> _items = [];
    private IDiscountStrategy _discountStrategy = new NoDiscount();

    public decimal Subtotal => _items.Sum(item => item.LineTotal);

    public decimal Discount
    {
        get
        {
            var discount = _discountStrategy.Calculate(_items);

            if (discount < 0)
                throw new InvalidOperationException("A discount cannot be negative.");

            // A 200 voucher on a cart of 150 takes off 150. The shop never owes the customer money.
            return Math.Min(Math.Round(discount, 2, MidpointRounding.AwayFromZero), Subtotal);
        }
    }

    public decimal Total => Subtotal - Discount;

    public void Add(CartItem item)
    {
        ArgumentNullException.ThrowIfNull(item);
        _items.Add(item);
    }

    /// <summary>Replaces the current discount. Discounts are not combined.</summary>
    public void ApplyDiscount(IDiscountStrategy discountStrategy)
        => _discountStrategy = discountStrategy ?? throw new ArgumentNullException(nameof(discountStrategy));
}
