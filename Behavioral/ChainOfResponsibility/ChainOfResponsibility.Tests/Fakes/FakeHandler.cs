using ChainOfResponsibility.Handlers;
using ChainOfResponsibility.Refunds;

namespace ChainOfResponsibility.Tests.Fakes;

/// <summary>Remembers the requests it was asked about and returns a fixed decision. Null means "not responsible".</summary>
public sealed class FakeHandler(RefundDecision? decision, RefundHandler? next = null) : RefundHandler(next)
{
    public List<RefundRequest> Received { get; } = [];

    protected override RefundDecision? Decide(RefundRequest request)
    {
        Received.Add(request);
        return decision;
    }
}
