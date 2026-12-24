namespace Strategy.Carts;

public sealed record CartItem
{
    public string Name { get; }
    public decimal UnitPrice { get; }
    public int Quantity { get; }
    public decimal LineTotal => UnitPrice * Quantity;

    public CartItem(string name, decimal unitPrice, int quantity)
    {
        ArgumentException.ThrowIfNullOrWhiteSpace(name);
        ArgumentOutOfRangeException.ThrowIfNegative(unitPrice);
        ArgumentOutOfRangeException.ThrowIfNegativeOrZero(quantity);

        Name = name;
        UnitPrice = unitPrice;
        Quantity = quantity;
    }
}
