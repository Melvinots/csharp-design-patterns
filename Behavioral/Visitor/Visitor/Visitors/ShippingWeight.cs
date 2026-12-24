using Visitor.Items;

namespace Visitor.Visitors;

/// <summary>A Concrete Visitor: how many kilograms one item adds to the parcel.</summary>
public sealed class ShippingWeight : ICartItemVisitor<decimal>
{
    public decimal Visit(PhysicalProduct product) => product.WeightKg;

    public decimal Visit(DigitalProduct product) => 0m;

    public decimal Visit(GiftCard giftCard) => 0m;
}
