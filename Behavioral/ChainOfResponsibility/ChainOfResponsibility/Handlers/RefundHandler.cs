using ChainOfResponsibility.Refunds;

namespace ChainOfResponsibility.Handlers;

/// <summary>
/// The Handler: one link of the chain. It decides about a request, or passes it to the next link.
/// The next link is set once, in the constructor, so a chain can never form a circle.
/// </summary>
public abstract class RefundHandler(RefundHandler? next)
{
    public RefundDecision Handle(RefundRequest request)
    {
        ArgumentNullException.ThrowIfNull(request);

        return Decide(request)
            ?? next?.Handle(request)
            ?? new RefundDecision(RefundOutcome.Undecided, "Nobody in the chain may decide about this request.");
    }

    /// <returns>A decision, or null if this handler is not responsible.</returns>
    protected abstract RefundDecision? Decide(RefundRequest request);
}
