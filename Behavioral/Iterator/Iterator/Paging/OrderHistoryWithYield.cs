using System.Collections;
using Iterator.Orders;

namespace Iterator.Paging;

/// <summary>
/// The same as <see cref="OrderHistory"/>, but the compiler writes the iterator class.
/// This is how you would do it in a real project.
/// </summary>
public sealed class OrderHistoryWithYield : IEnumerable<Order>
{
    private readonly IOrderSource _source;

    public OrderHistoryWithYield(IOrderSource source)
        => _source = source ?? throw new ArgumentNullException(nameof(source));

    public IEnumerator<Order> GetEnumerator()
    {
        for (var pageNumber = 1; ; pageNumber++)
        {
            var page = _source.LoadPage(pageNumber);

            foreach (var order in page.Orders)
            {
                yield return order; // pauses here until the caller asks for the next order
            }

            if (!page.HasMore)
                yield break;
        }
    }

    IEnumerator IEnumerable.GetEnumerator() => GetEnumerator();
}
