using Composite.Models;

namespace Composite.Interfaces;

/// <summary>
/// The Component: the only type checkout needs to know.
/// A single product and a whole kit of kits look exactly the same through it.
/// </summary>
public interface ICartItem
{
    string Name { get; }

    /// <summary>Price after discounts. A bundle prices its whole subtree.</summary>
    decimal GetPrice();

    /// <summary>Physical weight in kg. Discounts never change it.</summary>
    decimal GetWeightKg();

    /// <summary>
    /// Invoice lines for this item and everything inside it, parent before children.
    /// <see cref="InvoiceLine.Depth"/> is relative to this item:
    /// its own line is 0 and each nesting level below it adds 1.
    /// </summary>
    IEnumerable<InvoiceLine> ToInvoiceLines();
}
