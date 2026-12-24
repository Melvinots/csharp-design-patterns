using ChainOfResponsibility.Refunds;
using ChainOfResponsibility.Tests.Fakes;

namespace ChainOfResponsibility.Tests.Handlers;

/// <summary>How a chain passes requests on, tested without any refund rules.</summary>
public sealed class RefundHandlerTests
{
    private static readonly RefundRequest Request = new(1001, 100m, daysSincePurchase: 1, earlierRefunds: 0);
    private static readonly RefundDecision Approved = new(RefundOutcome.Approved, "Fake");

    [Fact]
    public void Decision_StopsTheChain()
    {
        var last = new FakeHandler(new RefundDecision(RefundOutcome.Rejected, "Too late"));
        var first = new FakeHandler(Approved, last);

        Assert.Same(Approved, first.Handle(Request));
        Assert.Empty(last.Received);
    }

    [Fact]
    public void NoDecision_PassesTheSameRequestOn()
    {
        var last = new FakeHandler(Approved);
        var middle = new FakeHandler(null, last);
        var first = new FakeHandler(null, middle);

        Assert.Same(Approved, first.Handle(Request));
        Assert.Same(Request, Assert.Single(first.Received));
        Assert.Same(Request, Assert.Single(middle.Received));
        Assert.Same(Request, Assert.Single(last.Received));
    }

    [Fact]
    public void EndOfTheChain_IsUndecided()
    {
        var chain = new FakeHandler(null, new FakeHandler(null));

        Assert.Equal(RefundOutcome.Undecided, chain.Handle(Request).Outcome);
    }

    [Fact]
    public void NullRequest_IsRejected_BeforeAnyHandlerSeesIt()
    {
        var handler = new FakeHandler(Approved);

        Assert.Throws<ArgumentNullException>(() => handler.Handle(null!));
        Assert.Empty(handler.Received);
    }
}
