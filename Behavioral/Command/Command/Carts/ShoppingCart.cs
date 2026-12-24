namespace Command.Carts;

/// <summary>The Receiver: does the real work. It knows nothing about commands, undo or redo.</summary>
public sealed class ShoppingCart
{
    // Sorted by name, so the cart looks the same after an undo as it did before.
    private readonly SortedDictionary<string, int> _quantities = new(StringComparer.Ordinal);

    /// <summary>The products in the cart with their quantities.</summary>
    public IReadOnlyDictionary<string, int> Items => _quantities;

    public int GetQuantity(string product) => _quantities.GetValueOrDefault(product);

    public void Add(string product, int quantity)
    {
        ArgumentException.ThrowIfNullOrWhiteSpace(product);
        ArgumentOutOfRangeException.ThrowIfNegativeOrZero(quantity);

        _quantities[product] = GetQuantity(product) + quantity;
    }

    public void Remove(string product, int quantity)
    {
        ArgumentException.ThrowIfNullOrWhiteSpace(product);
        ArgumentOutOfRangeException.ThrowIfNegativeOrZero(quantity);

        var remaining = GetQuantity(product) - quantity;

        if (remaining < 0)
            throw new InvalidOperationException($"The cart does not contain {quantity} x {product}.");

        if (remaining == 0)
            _quantities.Remove(product);
        else
            _quantities[product] = remaining;
    }
}
