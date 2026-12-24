using Observer.Orders;
using Observer.Tests.Fakes;
using Observer.Tracking;

namespace Observer.Tests.Tracking;

public sealed class OrderTrackerTests
{
    private static readonly Order Order = new(1001, "alice@example.com", 1250m);

    private readonly OrderTracker _tracker = new();

    // ---------- Notifying

    [Fact]
    public void EveryObserver_ReceivesEveryChange_InOrder()
    {
        var first = new FakeObserver();
        var second = new FakeObserver();
        _tracker.Subscribe(first);
        _tracker.Subscribe(second);

        _tracker.Place(Order);
        _tracker.UpdateStatus(1001, OrderStatus.Shipped);

        OrderStatusChanged[] expected = [new(Order, OrderStatus.Placed), new(Order, OrderStatus.Shipped)];
        Assert.Equal(expected, first.Received);
        Assert.Equal(expected, second.Received);
    }

    [Fact]
    public void SameStatusAgain_NotifiesNobody()
    {
        var observer = new FakeObserver();
        _tracker.Place(Order);
        _tracker.Subscribe(observer);

        _tracker.UpdateStatus(1001, OrderStatus.Placed);

        Assert.Empty(observer.Received);
    }

    [Fact]
    public void Observer_SeesTheNewStatus_WhenItAsksTheTracker()
    {
        OrderStatus? seen = null;
        _tracker.Place(Order);
        _tracker.Subscribe(new FakeObserver(() => seen = _tracker.GetStatus(1001)));

        _tracker.UpdateStatus(1001, OrderStatus.Shipped);

        Assert.Equal(OrderStatus.Shipped, seen);
    }

    [Fact]
    public void Tracker_WorksWithoutObservers()
    {
        _tracker.Place(Order);
        _tracker.UpdateStatus(1001, OrderStatus.Delivered);

        Assert.Equal(OrderStatus.Delivered, _tracker.GetStatus(1001));
    }

    // ---------- Subscribing and unsubscribing

    [Fact]
    public void LateObserver_ReceivesOnlyNewChanges()
    {
        var observer = new FakeObserver();
        _tracker.Place(Order);

        _tracker.Subscribe(observer);
        _tracker.UpdateStatus(1001, OrderStatus.Shipped);

        Assert.Equal(OrderStatus.Shipped, Assert.Single(observer.Received).Status);
    }

    [Fact]
    public void Dispose_StopsOnlyThatObserver()
    {
        var leaving = new FakeObserver();
        var staying = new FakeObserver();
        var subscription = _tracker.Subscribe(leaving);
        _tracker.Subscribe(staying);

        subscription.Dispose();
        _tracker.Place(Order);

        Assert.Empty(leaving.Received);
        Assert.Single(staying.Received);
    }

    [Fact]
    public void OldSubscription_DisposedAgain_DoesNotEndANewOne()
    {
        var observer = new FakeObserver();
        var oldSubscription = _tracker.Subscribe(observer);
        oldSubscription.Dispose();
        _tracker.Subscribe(observer);

        oldSubscription.Dispose();
        _tracker.Place(Order);

        Assert.Single(observer.Received);
    }

    [Fact]
    public void Observer_MayUnsubscribeWhileItIsNotified()
    {
        IDisposable? subscription = null;
        var once = new FakeObserver(() => subscription!.Dispose());
        var other = new FakeObserver();
        subscription = _tracker.Subscribe(once);
        _tracker.Subscribe(other);

        _tracker.Place(Order);
        _tracker.UpdateStatus(1001, OrderStatus.Shipped);

        Assert.Single(once.Received);
        Assert.Equal(2, other.Received.Count);
    }

    [Fact]
    public void Subscribe_TheSameObserverTwice_Throws()
    {
        var observer = new FakeObserver();
        _tracker.Subscribe(observer);

        Assert.Throws<InvalidOperationException>(() => _tracker.Subscribe(observer));
    }

    // ---------- A broken observer

    [Fact]
    public void BrokenObserver_DoesNotStopTheOthers_AndTheErrorIsReported()
    {
        var error = new InvalidOperationException("Mail server is down.");
        var healthy = new FakeObserver();
        _tracker.Subscribe(new FakeObserver(() => throw error));
        _tracker.Subscribe(healthy);

        var exception = Assert.Throws<AggregateException>(() => _tracker.Place(Order));

        Assert.Same(error, Assert.Single(exception.InnerExceptions));
        Assert.Single(healthy.Received);
        Assert.Equal(OrderStatus.Placed, _tracker.GetStatus(1001));
    }

    // ---------- Input rules

    [Fact]
    public void Place_TheSameOrderTwice_Throws_AndNotifiesNobody()
    {
        var observer = new FakeObserver();
        _tracker.Place(Order);
        _tracker.UpdateStatus(1001, OrderStatus.Shipped);
        _tracker.Subscribe(observer);

        Assert.Throws<InvalidOperationException>(() => _tracker.Place(Order));

        Assert.Empty(observer.Received);
        Assert.Equal(OrderStatus.Shipped, _tracker.GetStatus(1001));
    }

    [Fact]
    public void UnknownOrder_Throws()
    {
        Assert.Throws<KeyNotFoundException>(() => _tracker.UpdateStatus(404, OrderStatus.Shipped));
        Assert.Throws<KeyNotFoundException>(() => _tracker.GetStatus(404));
    }

    [Fact]
    public void Null_IsRejected()
    {
        Assert.Throws<ArgumentNullException>(() => _tracker.Subscribe(null!));
        Assert.Throws<ArgumentNullException>(() => _tracker.Place(null!));
    }

    [Fact]
    public void Order_RejectsInvalidValues()
    {
        Assert.Throws<ArgumentOutOfRangeException>("id", () => new Order(0, "alice@example.com", 1m));
        Assert.Throws<ArgumentException>("customerEmail", () => new Order(1, " ", 1m));
        Assert.Throws<ArgumentOutOfRangeException>("total", () => new Order(1, "alice@example.com", -1m));
    }
}
