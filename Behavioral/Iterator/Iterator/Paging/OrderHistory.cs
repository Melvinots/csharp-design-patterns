using System.Collections;
using Iterator.Orders;

namespace Iterator.Paging;

/// <summary>
/// The Aggregate: all orders as one sequence. The caller never sees that they come in pages.
/// </summary>
public sealed class OrderHistory : IEnumerable<Order>
{
    private readonly IOrderSource _source;

    public OrderHistory(IOrderSource source)
        => _source = source ?? throw new ArgumentNullException(nameof(source));

    // A new iterator each time, so two loops never disturb each other.
    public IEnumerator<Order> GetEnumerator() => new OrderIterator(_source);

    IEnumerator IEnumerable.GetEnumerator() => GetEnumerator();
}
