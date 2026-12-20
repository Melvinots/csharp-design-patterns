using Composite.Interfaces;
using Composite.Models;

namespace Composite.Tests.Fakes;

/// <summary>
/// A test-only COMPOSITE that is not a <c>Bundle</c>: it reports its own line at depth 0
/// and one child line at depth 1. A parent bundle must keep that structure.
/// </summary>
public sealed class FakeSectionItem : ICartItem
{
    public string Name => "Section";

    public decimal GetPrice() => 10m;

    public decimal GetWeightKg() => 0m;

    public IEnumerable<InvoiceLine> ToInvoiceLines()
    {
        yield return new InvoiceLine(0, "Section", 10m);
        yield return new InvoiceLine(1, "Section child", 10m);
    }
}
