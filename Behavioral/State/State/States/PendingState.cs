using State.Orders;

namespace State.States;

/// <summary>Waiting for payment.</summary>
public sealed class PendingState : OrderState
{
    public override OrderStatus Status => OrderStatus.Pending;

    public override OrderState Pay() => new PaidState();

    // Nothing was paid, so there is nothing to refund.
    public override OrderState Cancel(Order order) => new CancelledState();
}
