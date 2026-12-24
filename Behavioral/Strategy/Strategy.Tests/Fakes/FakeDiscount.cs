using Strategy.Carts;
using Strategy.Discounts;

namespace Strategy.Tests.Fakes;

/// <summary>A discount the production code has never heard of. Returns a fixed value and remembers what it was given.</summary>
public sealed class FakeDiscount(decimal discount) : IDiscountStrategy
{
    public IReadOnlyCollection<CartItem> ReceivedItems { get; private set; } = [];

    public decimal Calculate(IReadOnlyCollection<CartItem> items)
    {
        ReceivedItems = [.. items];
        return discount;
    }
}
