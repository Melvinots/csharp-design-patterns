using State.Orders;

namespace State.States;

/// <summary>Paid and waiting in the warehouse.</summary>
public sealed class PaidState : OrderState
{
    public override OrderStatus Status => OrderStatus.Paid;

    public override OrderState Ship() => new ShippedState();

    public override OrderState Cancel(Order order)
    {
        order.Refund();
        return new CancelledState();
    }
}
