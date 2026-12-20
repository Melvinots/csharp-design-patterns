using Composite.Interfaces;
using Composite.Models;

namespace Composite.Items;

/// <summary>A Leaf: a physical product with a price and a weight.</summary>
public sealed class Product : ICartItem
{
    private readonly decimal _price;
    private readonly decimal _weightKg;

    public string Name { get; }

    public Product(string name, decimal price, decimal weightKg)
    {
        if (string.IsNullOrWhiteSpace(name))
            throw new ArgumentException("Name cannot be empty.", nameof(name));

        if (price < 0)
            throw new ArgumentOutOfRangeException(nameof(price));

        if (weightKg < 0)
            throw new ArgumentOutOfRangeException(nameof(weightKg));

        Name = name;
        _price = price;
        _weightKg = weightKg;
    }

    public decimal GetPrice() => _price;

    public decimal GetWeightKg() => _weightKg;

    public IEnumerable<InvoiceLine> ToInvoiceLines()
    {
        yield return new InvoiceLine(Depth: 0, Name: Name, Amount: GetPrice());
    }
}
