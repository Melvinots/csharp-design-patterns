using Observer.Orders;

namespace Observer.Tracking;

/// <summary>
/// The Subject: knows the status of every order and tells its observers when one changes.
/// It never knows who they are or what they do with the message.
/// </summary>
public sealed class OrderTracker
{
    private readonly List<IOrderObserver> _observers = [];
    private readonly Dictionary<int, OrderStatusChanged> _latest = [];

    /// <returns>Dispose it to stop receiving messages.</returns>
    public IDisposable Subscribe(IOrderObserver observer)
    {
        ArgumentNullException.ThrowIfNull(observer);

        // Subscribed twice would mean, for example, two emails for every change.
        if (_observers.Contains(observer))
            throw new InvalidOperationException("This observer is already subscribed.");

        _observers.Add(observer);
        return new Subscription(() => _observers.Remove(observer));
    }

    public OrderStatus GetStatus(int orderId) => FindLatest(orderId).Status;

    public void Place(Order order)
    {
        ArgumentNullException.ThrowIfNull(order);

        var change = new OrderStatusChanged(order, OrderStatus.Placed);

        if (!_latest.TryAdd(order.Id, change))
            throw new InvalidOperationException($"Order {order.Id} was already placed.");

        Notify(change);
    }

    public void UpdateStatus(int orderId, OrderStatus status)
    {
        var latest = FindLatest(orderId);

        if (latest.Status == status)
            return; // nothing changed, so there is nothing to announce

        var change = latest with { Status = status };
        _latest[orderId] = change;

        Notify(change);
    }

    private void Notify(OrderStatusChanged change)
    {
        var errors = new List<Exception>();

        // A copy of the list, because an observer may unsubscribe while it is being notified.
        foreach (var observer in _observers.ToArray())
        {
            try
            {
                observer.OnStatusChanged(change);
            }
            catch (Exception ex)
            {
                errors.Add(ex); // one broken observer must not silence the others
            }
        }

        if (errors.Count > 0)
            throw new AggregateException("The status was changed, but some observers failed.", errors);
    }

    private OrderStatusChanged FindLatest(int orderId)
        => _latest.TryGetValue(orderId, out var latest)
            ? latest
            : throw new KeyNotFoundException($"Order {orderId} is not tracked.");

    private sealed class Subscription(Action unsubscribe) : IDisposable
    {
        private Action? _unsubscribe = unsubscribe;

        public void Dispose()
        {
            _unsubscribe?.Invoke();
            _unsubscribe = null; // a second Dispose must not end a newer subscription of the same observer
        }
    }
}
