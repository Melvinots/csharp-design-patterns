namespace AbstractFactory.Models;

public sealed record CartItem
{
    public string Name { get; }
    public decimal Price { get; }

    public CartItem(string name, decimal price)
    {
        ArgumentException.ThrowIfNullOrWhiteSpace(name);
        ArgumentOutOfRangeException.ThrowIfNegative(price);

        if (decimal.Round(price, 2) != price)
            throw new ArgumentException("A price cannot have more than two decimals.", nameof(price));

        Name = name;
        Price = price;
    }
}
