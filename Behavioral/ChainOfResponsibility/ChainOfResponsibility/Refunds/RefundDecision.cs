namespace ChainOfResponsibility.Refunds;

public enum RefundOutcome
{
    Approved,
    Rejected,

    /// <summary>The request reached the end of the chain and nobody was allowed to decide.</summary>
    Undecided
}

public sealed record RefundDecision(RefundOutcome Outcome, string Reason);
