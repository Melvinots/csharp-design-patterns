using Observer.Orders;

namespace Observer.Tracking;

/// <summary>The message observers receive. Immutable, because all of them get the same object.</summary>
public sealed record OrderStatusChanged(Order Order, OrderStatus Status);
