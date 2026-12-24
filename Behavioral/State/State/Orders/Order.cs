using State.States;

namespace State.Orders;

/// <summary>
/// The Context: passes every action to its current state and never checks which state that is.
/// </summary>
public sealed class Order
{
    private OrderState _state = new PendingState();

    public int Id { get; }
    public decimal Total { get; }
    public string? TrackingNumber { get; private set; }
    public decimal RefundedAmount { get; private set; }
    public OrderStatus Status => _state.Status;

    public Order(int id, decimal total)
    {
        ArgumentOutOfRangeException.ThrowIfNegativeOrZero(id);
        ArgumentOutOfRangeException.ThrowIfNegativeOrZero(total);

        Id = id;
        Total = total;
    }

    // Each action returns the next state. If it is not allowed, the state throws and nothing changes.
    public void Pay() => _state = _state.Pay();

    public void Ship(string trackingNumber)
    {
        ArgumentException.ThrowIfNullOrWhiteSpace(trackingNumber);

        _state = _state.Ship();
        TrackingNumber = trackingNumber;
    }

    public void Deliver() => _state = _state.Deliver();

    public void Cancel() => _state = _state.Cancel(this);

    /// <summary>For the states only: gives the customer the full amount back.</summary>
    internal void Refund() => RefundedAmount = Total; // SIMULATED: No money is moved.
}
