using Observer.Tracking;

namespace Observer.Tests.Fakes;

/// <summary>Remembers every message. The optional action runs on each one, for example to throw or to unsubscribe.</summary>
public sealed class FakeObserver(Action? onMessage = null) : IOrderObserver
{
    public List<OrderStatusChanged> Received { get; } = [];

    public void OnStatusChanged(OrderStatusChanged change)
    {
        Received.Add(change);
        onMessage?.Invoke();
    }
}
