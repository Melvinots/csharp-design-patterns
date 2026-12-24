using Observer.Orders;
using Observer.Tracking;

namespace Observer.Observers;

/// <summary>A Concrete Observer: gives one point for every full 100 spent, once the order is delivered.</summary>
public sealed class LoyaltyProgram : IOrderObserver
{
    private readonly Dictionary<string, int> _points = [];

    public int GetPoints(string customerEmail) => _points.GetValueOrDefault(customerEmail);

    public void OnStatusChanged(OrderStatusChanged change)
    {
        if (change.Status != OrderStatus.Delivered)
            return;

        var email = change.Order.CustomerEmail;
        _points[email] = GetPoints(email) + (int)(change.Order.Total / 100m);
    }
}
