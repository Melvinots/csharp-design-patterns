namespace Observer.Tracking;

/// <summary>The Observer: anything that wants to know when the status of an order changes.</summary>
public interface IOrderObserver
{
    void OnStatusChanged(OrderStatusChanged change);
}
