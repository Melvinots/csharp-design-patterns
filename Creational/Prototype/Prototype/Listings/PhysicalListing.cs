namespace Prototype.Listings;

/// <summary>A Concrete Prototype: a product that is stored in a warehouse and shipped.</summary>
public sealed class PhysicalListing : Listing
{
    public decimal WeightKg { get; }
    public int Stock { get; private set; }

    public PhysicalListing(string sku, string title, decimal price, decimal weightKg)
        : base(sku, title, price)
    {
        ArgumentOutOfRangeException.ThrowIfNegativeOrZero(weightKg);
        WeightKg = weightKg;
    }

    // Stock is left out on purpose: copying a page does not put more products in the warehouse.
    private PhysicalListing(PhysicalListing source, string newSku)
        : base(source, newSku)
    {
        WeightKg = source.WeightKg;
    }

    public override PhysicalListing Clone(string newSku) => new(this, newSku);

    public void AddStock(int quantity)
    {
        ArgumentOutOfRangeException.ThrowIfNegativeOrZero(quantity);
        Stock += quantity;
    }
}
