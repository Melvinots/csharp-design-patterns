using Visitor.Items;

namespace Visitor.Visitors;

/// <summary>A Concrete Visitor: the tax for one item. The rates are examples, not real tax rules.</summary>
public sealed class TaxCalculator : ICartItemVisitor<decimal>
{
    private const decimal PhysicalRate = 0.12m;
    private const decimal DigitalRate = 0.05m;

    public decimal Visit(PhysicalProduct product) => TaxOn(product.Price, PhysicalRate);

    public decimal Visit(DigitalProduct product) => TaxOn(product.Price, DigitalRate);

    // Tax is paid later, on whatever is bought with the gift card.
    public decimal Visit(GiftCard giftCard) => 0m;

    private static decimal TaxOn(decimal price, decimal rate)
        => Math.Round(price * rate, 2, MidpointRounding.AwayFromZero);
}
