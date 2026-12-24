namespace ChainOfResponsibility.Refunds;

public sealed record RefundRequest
{
    public int OrderId { get; }
    public decimal Amount { get; }
    public int DaysSincePurchase { get; }

    /// <summary>How many refunds this customer already had this year.</summary>
    public int EarlierRefunds { get; }

    public RefundRequest(int orderId, decimal amount, int daysSincePurchase, int earlierRefunds)
    {
        ArgumentOutOfRangeException.ThrowIfNegativeOrZero(orderId);
        ArgumentOutOfRangeException.ThrowIfNegativeOrZero(amount);
        ArgumentOutOfRangeException.ThrowIfNegative(daysSincePurchase);
        ArgumentOutOfRangeException.ThrowIfNegative(earlierRefunds);

        OrderId = orderId;
        Amount = amount;
        DaysSincePurchase = daysSincePurchase;
        EarlierRefunds = earlierRefunds;
    }
}
