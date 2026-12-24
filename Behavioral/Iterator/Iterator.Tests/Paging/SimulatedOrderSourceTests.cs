using Iterator.Orders;

namespace Iterator.Tests.Paging;

public sealed class SimulatedOrderSourceTests
{
    [Theory]
    [InlineData(1, new[] { 1, 2 }, true)]
    [InlineData(2, new[] { 3, 4 }, false)] // exactly full, and still the last page
    [InlineData(3, new int[0], false)]
    public void LoadPage_ReturnsThatPage(int pageNumber, int[] expectedIds, bool expectedHasMore)
    {
        var source = new SimulatedOrderSource([new(1, 1m), new(2, 1m), new(3, 1m), new(4, 1m)], pageSize: 2);

        var page = source.LoadPage(pageNumber);

        Assert.Equal(expectedIds, page.Orders.Select(order => order.Id));
        Assert.Equal(expectedHasMore, page.HasMore);
        Assert.Equal(1, source.PagesLoaded);
    }

    [Fact]
    public void InvalidValues_AreRejected()
    {
        Assert.Throws<ArgumentNullException>(() => new SimulatedOrderSource(null!, 1));
        Assert.Throws<ArgumentOutOfRangeException>(() => new SimulatedOrderSource([], 0));
        Assert.Throws<ArgumentOutOfRangeException>(() => new SimulatedOrderSource([], 1).LoadPage(0));
    }
}
