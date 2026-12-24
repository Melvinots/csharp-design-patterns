namespace Visitor.Items;

/// <summary>A Concrete Element: a download.</summary>
public sealed class DigitalProduct : ICartItem
{
    public string Name { get; }
    public decimal Price { get; }

    public DigitalProduct(string name, decimal price)
    {
        ArgumentException.ThrowIfNullOrWhiteSpace(name);
        ArgumentOutOfRangeException.ThrowIfNegative(price);

        Name = name;
        Price = price;
    }

    // Looks the same as in the other items, but "this" is a DigitalProduct here.
    public TResult Accept<TResult>(ICartItemVisitor<TResult> visitor) => visitor.Visit(this);
}
