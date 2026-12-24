using State.Orders;

namespace State.States;

/// <summary>A final state: no action is allowed.</summary>
public sealed class CancelledState : OrderState
{
    public override OrderStatus Status => OrderStatus.Cancelled;
}
