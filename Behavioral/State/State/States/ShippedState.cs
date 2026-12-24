using State.Orders;

namespace State.States;

/// <summary>On its way. It can no longer be cancelled.</summary>
public sealed class ShippedState : OrderState
{
    public override OrderStatus Status => OrderStatus.Shipped;

    public override OrderState Deliver() => new DeliveredState();
}
