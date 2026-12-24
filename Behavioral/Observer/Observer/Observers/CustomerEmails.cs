using Observer.Tracking;

namespace Observer.Observers;

/// <summary>A Concrete Observer: tells the customer about every change.</summary>
public sealed class CustomerEmails : IOrderObserver
{
    private readonly List<string> _sent = [];

    public IReadOnlyList<string> Sent => _sent;

    // SIMULATED: No actual email is sent.
    public void OnStatusChanged(OrderStatusChanged change)
        => _sent.Add($"To {change.Order.CustomerEmail}: order {change.Order.Id} is {change.Status}");
}
