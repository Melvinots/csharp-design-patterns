using State.Orders;

namespace State.States;

/// <summary>A final state: no action is allowed.</summary>
public sealed class DeliveredState : OrderState
{
    public override OrderStatus Status => OrderStatus.Delivered;
}
