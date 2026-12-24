using Iterator.Paging;
using Iterator.Tests.Fakes;

namespace Iterator.Tests.Paging;

/// <summary>What only the hand-written iterator promises.</summary>
public sealed class OrderIteratorTests
{
    [Fact]
    public void Current_WithoutACurrentOrder_Throws()
    {
        using var iterator = new OrderIterator(new FakeOrderSource([1]));

        Assert.Throws<InvalidOperationException>(() => iterator.Current); // before the first order

        iterator.MoveNext();
        Assert.Equal(1, iterator.Current.Id);

        iterator.MoveNext();
        Assert.Throws<InvalidOperationException>(() => iterator.Current); // after the last one
    }

    [Fact]
    public void FailedPage_IsTriedAgain_AndNotSkipped()
    {
        var source = new FakeOrderSource([1], [2], [3]);
        using var iterator = new OrderIterator(source);
        iterator.MoveNext();
        source.FailsOnce = true;

        Assert.Throws<TimeoutException>(() => iterator.MoveNext());

        Assert.True(iterator.MoveNext());
        Assert.Equal(2, iterator.Current.Id);
    }

    [Fact]
    public void Reset_IsNotSupported()
    {
        using var iterator = new OrderIterator(new FakeOrderSource([1]));

        Assert.Throws<NotSupportedException>(iterator.Reset);
    }
}
