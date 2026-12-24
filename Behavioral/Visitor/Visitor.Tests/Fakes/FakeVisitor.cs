using Visitor.Items;

namespace Visitor.Tests.Fakes;

/// <summary>Returns which method was called, and with which item.</summary>
public sealed class FakeVisitor : ICartItemVisitor<(string Method, ICartItem Item)>
{
    public (string Method, ICartItem Item) Visit(PhysicalProduct product) => ("Physical", product);
    public (string Method, ICartItem Item) Visit(DigitalProduct product) => ("Digital", product);
    public (string Method, ICartItem Item) Visit(GiftCard giftCard) => ("GiftCard", giftCard);
}
