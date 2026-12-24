using ChainOfResponsibility.Refunds;

namespace ChainOfResponsibility.Handlers;

/// <summary>A Concrete Handler that can only reject. It belongs at the start of the chain.</summary>
public sealed class FraudCheck(RefundHandler? next = null) : RefundHandler(next)
{
    private const int MaxRefundsPerYear = 5;

    protected override RefundDecision? Decide(RefundRequest request)
        => request.EarlierRefunds >= MaxRefundsPerYear
            ? new RefundDecision(RefundOutcome.Rejected, $"Fraud check: {request.EarlierRefunds} refunds this year already")
            : null;
}
