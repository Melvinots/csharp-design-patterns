using Observer.Orders;
using Observer.Tracking;

namespace Observer.Observers;

/// <summary>A Concrete Observer: shows which orders still have to be packed.</summary>
public sealed class WarehouseBoard : IOrderObserver
{
    private readonly SortedSet<int> _ordersToPack = [];

    public IReadOnlyCollection<int> OrdersToPack => _ordersToPack;

    public void OnStatusChanged(OrderStatusChanged change)
    {
        if (change.Status == OrderStatus.Placed)
            _ordersToPack.Add(change.Order.Id);
        else
            _ordersToPack.Remove(change.Order.Id);
    }
}
