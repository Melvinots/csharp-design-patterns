using Strategy.Carts;

namespace Strategy.Discounts;

/// <summary>The Strategy: one way to work out how much a customer saves.</summary>
public interface IDiscountStrategy
{
    /// <returns>The amount to take off, zero or more. The cart rounds it and limits it to the subtotal.</returns>
    decimal Calculate(IReadOnlyCollection<CartItem> items);
}
