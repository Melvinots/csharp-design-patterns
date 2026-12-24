using System.Collections;
using Iterator.Orders;
using Iterator.Paging;
using Iterator.Tests.Fakes;

namespace Iterator.Tests.Paging;

/// <summary>Both versions must behave the same, so every test runs for both.</summary>
public abstract class OrderHistoryTests
{
    protected abstract IEnumerable<Order> Create(IOrderSource source);

    public sealed class WrittenByHand : OrderHistoryTests
    {
        protected override IEnumerable<Order> Create(IOrderSource source) => new OrderHistory(source);
    }

    public sealed class WithYield : OrderHistoryTests
    {
        protected override IEnumerable<Order> Create(IOrderSource source) => new OrderHistoryWithYield(source);
    }

    [Fact]
    public void Foreach_VisitsAllPagesInOrder_AndLoadsEachOnce()
    {
        var source = new FakeOrderSource([1, 2], [3, 4], [5]);

        Assert.Equal([1, 2, 3, 4, 5], Ids(Create(source)));
        Assert.Equal([1, 2, 3], source.LoadedPages);
    }

    [Fact]
    public void EmptyPages_AreSkipped()
    {
        Assert.Equal([1, 2], Ids(Create(new FakeOrderSource([], [1], [], [], [2], []))));
    }

    [Fact]
    public void NoOrders_IsAnEmptySequence()
    {
        Assert.Empty(Create(new FakeOrderSource([[]])));
    }

    // ---------- Only as much work as needed

    [Fact]
    public void NothingIsLoaded_BeforeTheFirstStep()
    {
        var source = new FakeOrderSource([1]);

        using var iterator = Create(source).GetEnumerator();
        Assert.Empty(source.LoadedPages);

        iterator.MoveNext();
        Assert.Equal([1], source.LoadedPages);
    }

    [Fact]
    public void ThePageIsLoaded_OnlyWhenItsFirstOrderIsNeeded()
    {
        var source = new FakeOrderSource([1, 2], [3, 4], [5]);
        var orders = Create(source);

        Assert.Equal([1, 2], Ids(orders.Take(2)));
        Assert.Equal([1], source.LoadedPages);

        source.LoadedPages.Clear();
        Assert.Equal([1, 2, 3], Ids(orders.Take(3)));
        Assert.Equal([1, 2], source.LoadedPages);
    }

    // ---------- Independent loops

    [Fact]
    public void EveryLoop_StartsAtTheBeginning()
    {
        var orders = Create(new FakeOrderSource([1, 2], [3]));

        Assert.Equal([1, 2, 3], Ids(orders));
        Assert.Equal([1, 2, 3], Ids(orders));
    }

    [Fact]
    public void TwoLoopsAtTheSameTime_DoNotDisturbEachOther()
    {
        var orders = Create(new FakeOrderSource([1, 2], [3]));
        using var slow = orders.GetEnumerator();
        using var fast = orders.GetEnumerator();

        slow.MoveNext();
        fast.MoveNext();
        fast.MoveNext();
        fast.MoveNext();

        Assert.Equal(1, slow.Current.Id);
        Assert.Equal(3, fast.Current.Id);
    }

    // ---------- Details of the interface

    [Fact]
    public void AfterTheEnd_MoveNextStaysFalse_WithoutLoadingMore()
    {
        var source = new FakeOrderSource([1]);
        using var iterator = Create(source).GetEnumerator();

        Assert.True(iterator.MoveNext());
        Assert.False(iterator.MoveNext());
        Assert.False(iterator.MoveNext());
        Assert.Equal([1], source.LoadedPages);
    }

    [Fact]
    public void OldNonGenericInterface_WorksToo()
    {
        IEnumerable orders = Create(new FakeOrderSource([1], [2]));
        var ids = new List<int>();

        foreach (object order in orders)
            ids.Add(((Order)order).Id);

        Assert.Equal([1, 2], ids);
    }

    [Fact]
    public void NullSource_IsRejected()
    {
        Assert.Throws<ArgumentNullException>(() => Create(null!));
    }

    private static int[] Ids(IEnumerable<Order> orders) => [.. orders.Select(order => order.Id)];
}
