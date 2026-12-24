namespace Visitor.Items;

/// <summary>A Concrete Element: money to spend later, sent by email.</summary>
public sealed class GiftCard : ICartItem
{
    public string Name => "Gift card";
    public decimal Price { get; }

    public GiftCard(decimal price)
    {
        ArgumentOutOfRangeException.ThrowIfNegativeOrZero(price);
        Price = price;
    }

    public TResult Accept<TResult>(ICartItemVisitor<TResult> visitor) => visitor.Visit(this);
}
