namespace Observer.Orders;

public sealed record Order
{
    public int Id { get; }
    public string CustomerEmail { get; }
    public decimal Total { get; }

    public Order(int id, string customerEmail, decimal total)
    {
        ArgumentOutOfRangeException.ThrowIfNegativeOrZero(id);
        ArgumentException.ThrowIfNullOrWhiteSpace(customerEmail);
        ArgumentOutOfRangeException.ThrowIfNegative(total);

        Id = id;
        CustomerEmail = customerEmail;
        Total = total;
    }
}
