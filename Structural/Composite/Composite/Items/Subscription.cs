using Composite.Interfaces;
using Composite.Models;

namespace Composite.Items;

/// <summary>
/// A Leaf: a recurring service. It has a monthly price and no weight.
/// Adding it needed no change to <see cref="Bundle"/> or to checkout.
/// </summary>
public sealed class Subscription : ICartItem
{
    private readonly decimal _monthlyPrice;

    public string Name { get; }

    public Subscription(string name, decimal monthlyPrice)
    {
        if (string.IsNullOrWhiteSpace(name))
            throw new ArgumentException("Name cannot be empty.", nameof(name));

        if (monthlyPrice < 0)
            throw new ArgumentOutOfRangeException(nameof(monthlyPrice));

        Name = name;
        _monthlyPrice = monthlyPrice;
    }

    public decimal GetPrice() => _monthlyPrice;

    public decimal GetWeightKg() => 0m;

    public IEnumerable<InvoiceLine> ToInvoiceLines()
    {
        yield return new InvoiceLine(Depth: 0, Name: Name, Amount: GetPrice());
    }
}
