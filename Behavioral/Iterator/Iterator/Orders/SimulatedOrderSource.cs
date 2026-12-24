namespace Iterator.Orders;

/// <summary>SIMULATED: a list in memory instead of a web service. Counts the loaded pages for the demo.</summary>
public sealed class SimulatedOrderSource : IOrderSource
{
    private readonly IReadOnlyList<Order> _orders;
    private readonly int _pageSize;

    public int PagesLoaded { get; private set; }

    public SimulatedOrderSource(IReadOnlyList<Order> orders, int pageSize)
    {
        ArgumentNullException.ThrowIfNull(orders);
        ArgumentOutOfRangeException.ThrowIfNegativeOrZero(pageSize);

        _orders = orders;
        _pageSize = pageSize;
    }

    public OrderPage LoadPage(int pageNumber)
    {
        ArgumentOutOfRangeException.ThrowIfNegativeOrZero(pageNumber);

        PagesLoaded++;

        return new OrderPage(
            Orders: _orders.Skip((pageNumber - 1) * _pageSize).Take(_pageSize).ToArray(),
            HasMore: pageNumber * _pageSize < _orders.Count);
    }
}
