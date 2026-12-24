namespace Visitor.Items;

/// <summary>A Concrete Element: a product that is sent in a parcel.</summary>
public sealed class PhysicalProduct : ICartItem
{
    public string Name { get; }
    public decimal Price { get; }
    public decimal WeightKg { get; }

    public PhysicalProduct(string name, decimal price, decimal weightKg)
    {
        ArgumentException.ThrowIfNullOrWhiteSpace(name);
        ArgumentOutOfRangeException.ThrowIfNegative(price);
        ArgumentOutOfRangeException.ThrowIfNegativeOrZero(weightKg);

        Name = name;
        Price = price;
        WeightKg = weightKg;
    }

    // "this" is a PhysicalProduct here, so the compiler selects Visit(PhysicalProduct).
    public TResult Accept<TResult>(ICartItemVisitor<TResult> visitor) => visitor.Visit(this);
}
