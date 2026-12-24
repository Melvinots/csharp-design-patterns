using Iterator.Orders;

namespace Iterator.Tests.Fakes;

/// <summary>Returns prepared pages and remembers which ones were loaded.</summary>
public sealed class FakeOrderSource(params int[][] orderIdsPerPage) : IOrderSource
{
    public List<int> LoadedPages { get; } = [];

    /// <summary>The next load fails once.</summary>
    public bool FailsOnce { get; set; }

    public OrderPage LoadPage(int pageNumber)
    {
        if (FailsOnce)
        {
            FailsOnce = false;
            throw new TimeoutException("The service did not answer.");
        }

        LoadedPages.Add(pageNumber);

        return new OrderPage(
            [.. orderIdsPerPage[pageNumber - 1].Select(id => new Order(id, 10m))],
            HasMore: pageNumber < orderIdsPerPage.Length);
    }
}
