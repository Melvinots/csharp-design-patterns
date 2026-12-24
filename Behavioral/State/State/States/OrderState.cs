using State.Orders;

namespace State.States;

/// <summary>
/// The State: every action an order can receive. An action is refused unless a state overrides it,
/// so each state lists only what it allows.
/// </summary>
public abstract class OrderState
{
    public abstract OrderStatus Status { get; }

    public virtual OrderState Pay() => throw NotAllowed("pay for");

    public virtual OrderState Ship() => throw NotAllowed("ship");

    public virtual OrderState Deliver() => throw NotAllowed("deliver");

    public virtual OrderState Cancel(Order order) => throw NotAllowed("cancel");

    private InvalidOperationException NotAllowed(string action)
        => new($"Cannot {action} an order that is {Status}.");
}
