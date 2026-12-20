using Composite.Interfaces;
using Composite.Models;

namespace Composite.Tests.Fakes;

/// <summary>A test-only leaf. <c>Bundle</c> must work with it without knowing this class.</summary>
public sealed class FakeCartItem : ICartItem
{
    private readonly decimal _price;
    private readonly decimal _weightKg;

    public string Name { get; }

    public FakeCartItem(string name, decimal price, decimal weightKg)
    {
        Name = name;
        _price = price;
        _weightKg = weightKg;
    }

    public decimal GetPrice() => _price;

    public decimal GetWeightKg() => _weightKg;

    public IEnumerable<InvoiceLine> ToInvoiceLines()
    {
        yield return new InvoiceLine(0, Name, _price);
    }
}
