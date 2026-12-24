using System.Collections;
using Iterator.Orders;

namespace Iterator.Paging;

/// <summary>
/// The Iterator, written by hand: remembers the position of one loop and loads the next page only when it is needed.
/// </summary>
public sealed class OrderIterator(IOrderSource source) : IEnumerator<Order>
{
    private OrderPage? _page;
    private int _pageNumber;
    private int _index = -1; // before the first order

    public Order Current => _page is not null && _index < _page.Orders.Count
        ? _page.Orders[_index]
        : throw new InvalidOperationException("There is no current order. Call MoveNext first and check its result.");

    object IEnumerator.Current => Current;

    public bool MoveNext()
    {
        _index++;

        // A loop instead of an "if", because a page may be empty while there are more pages.
        while (_page is null || _index >= _page.Orders.Count)
        {
            if (_page is { HasMore: false })
                return false;

            // The number is increased after loading, so a failed page is tried again and not skipped.
            _page = source.LoadPage(_pageNumber + 1);
            _pageNumber++;
            _index = 0;
        }

        return true;
    }

    // An old part of the interface that foreach never calls. To start again, ask for a new iterator.
    public void Reset() => throw new NotSupportedException();

    public void Dispose()
    {
        // Nothing to clean up. An iterator over a file or a database would close it here.
    }
}
