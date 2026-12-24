namespace Visitor.Items;

/// <summary>
/// The Visitor: one operation, with one method for each kind of item.
/// A new kind of item needs a new method here, and the compiler then points to every visitor that lacks it.
/// </summary>
/// <typeparam name="TResult">What the operation returns for one item.</typeparam>
public interface ICartItemVisitor<out TResult>
{
    TResult Visit(PhysicalProduct product);
    TResult Visit(DigitalProduct product);
    TResult Visit(GiftCard giftCard);
}
