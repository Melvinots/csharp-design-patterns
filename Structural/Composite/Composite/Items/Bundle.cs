using Composite.Interfaces;
using Composite.Models;

namespace Composite.Items;

/// <summary>
/// The Composite: a kit that holds products and other kits, to any depth.
/// It prices, weighs and lists its children by asking them, never by checking their type.
/// <para>
/// Rounding policy: every bundle rounds its own price to 2 decimals
/// (<see cref="MidpointRounding.AwayFromZero"/>), so a nested bundle hands a rounded
/// price to its parent. Weights are never rounded or discounted.
/// </para>
/// </summary>
public sealed class Bundle : ICartItem
{
    private readonly List<ICartItem> _items = [];

    public string Name { get; }

    public decimal DiscountPercent { get; }

    /// <summary>The children, read-only. Only <see cref="Add"/> can change them.</summary>
    public IReadOnlyList<ICartItem> Items => _items.AsReadOnly();

    public Bundle(string name, decimal discountPercent)
    {
        if (string.IsNullOrWhiteSpace(name))
            throw new ArgumentException("Name cannot be empty.", nameof(name));

        if (discountPercent < 0 || discountPercent > 100)
            throw new ArgumentOutOfRangeException(nameof(discountPercent));

        Name = name;
        DiscountPercent = discountPercent;
    }

    // Safe composite: only Bundle has Add. Products and subscriptions cannot be given children.
    public void Add(ICartItem item)
    {
        ArgumentNullException.ThrowIfNull(item);

        // Adding a bundle that is, or contains, this one would make GetPrice() recurse forever.
        // (Also covers adding a bundle to itself.) The same bundle in two PARENTS is fine.
        if (item is Bundle candidate && ContainsBundle(candidate, this))
        {
            throw new InvalidOperationException(
                "A bundle cannot contain itself or one of its ancestors (cycle).");
        }

        _items.Add(item);
    }

    // Is target anywhere inside current (or current itself)?
    private static bool ContainsBundle(Bundle current, Bundle target)
    {
        if (ReferenceEquals(current, target))
            return true;

        foreach (var item in current._items)
        {
            if (item is Bundle child && ContainsBundle(child, target))
                return true;
        }

        return false;
    }

    // Price the children, then apply this bundle's own discount.
    public decimal GetPrice()
    {
        decimal subtotal = 0m;

        foreach (var item in _items)
        {
            subtotal += item.GetPrice();
        }

        decimal discountedPrice = subtotal * (1m - DiscountPercent / 100m);

        return decimal.Round(discountedPrice, 2, MidpointRounding.AwayFromZero);
    }

    // Discounts never affect physical weight.
    public decimal GetWeightKg()
    {
        decimal totalWeight = 0m;

        foreach (var item in _items)
        {
            totalWeight += item.GetWeightKg();
        }

        return totalWeight;
    }

    // This bundle first, then everything inside it one level deeper (parent before children).
    // Each child describes itself relative to itself; the parent only shifts the depth by one.
    // That keeps working for any ICartItem, including ones with children of their own.
    public IEnumerable<InvoiceLine> ToInvoiceLines()
    {
        yield return new InvoiceLine(Depth: 0, Name: Name, Amount: GetPrice());

        foreach (var item in _items)
        {
            foreach (var line in item.ToInvoiceLines())
            {
                yield return line with { Depth = line.Depth + 1 };
            }
        }
    }
}
