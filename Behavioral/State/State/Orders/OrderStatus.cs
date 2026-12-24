namespace State.Orders;

/// <summary>A label for display. The behavior is in the state classes, not in checks on this enum.</summary>
public enum OrderStatus
{
    Pending,
    Paid,
    Shipped,
    Delivered,
    Cancelled
}
