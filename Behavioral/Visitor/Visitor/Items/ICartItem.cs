namespace Visitor.Items;

/// <summary>The Element: something in the cart that lets a visitor in.</summary>
public interface ICartItem
{
    string Name { get; }
    decimal Price { get; }

    /// <summary>Calls the visitor method that belongs to this kind of item, and returns its result.</summary>
    TResult Accept<TResult>(ICartItemVisitor<TResult> visitor);
}
