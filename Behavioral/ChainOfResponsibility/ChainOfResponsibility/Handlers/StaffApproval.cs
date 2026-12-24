using ChainOfResponsibility.Refunds;

namespace ChainOfResponsibility.Handlers;

/// <summary>
/// A Concrete Handler: an employee who may approve refunds up to a limit.
/// A team lead and a manager differ only in these values, so they are two objects of one class.
/// </summary>
public sealed class StaffApproval : RefundHandler
{
    private readonly string _role;
    private readonly decimal _limit;

    public StaffApproval(string role, decimal limit, RefundHandler? next = null)
        : base(next)
    {
        ArgumentException.ThrowIfNullOrWhiteSpace(role);
        ArgumentOutOfRangeException.ThrowIfNegativeOrZero(limit);

        _role = role;
        _limit = limit;
    }

    // SIMULATED: a real employee would look at the request. Here, everything within the limit is approved.
    protected override RefundDecision? Decide(RefundRequest request)
        => request.Amount <= _limit
            ? new RefundDecision(RefundOutcome.Approved, $"{_role}: within the limit")
            : null;
}
