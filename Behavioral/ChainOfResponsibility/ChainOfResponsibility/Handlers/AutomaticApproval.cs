using ChainOfResponsibility.Refunds;

namespace ChainOfResponsibility.Handlers;

/// <summary>A Concrete Handler: approves small and recent refunds without a person.</summary>
public sealed class AutomaticApproval(RefundHandler? next = null) : RefundHandler(next)
{
    private const decimal MaxAmount = 500m;
    private const int MaxDays = 30;

    protected override RefundDecision? Decide(RefundRequest request)
        => request.Amount <= MaxAmount && request.DaysSincePurchase <= MaxDays
            ? new RefundDecision(RefundOutcome.Approved, "Automatic: small and recent")
            : null;
}
