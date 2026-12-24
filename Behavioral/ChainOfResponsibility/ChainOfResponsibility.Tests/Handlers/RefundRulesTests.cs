using ChainOfResponsibility.Handlers;
using ChainOfResponsibility.Refunds;

namespace ChainOfResponsibility.Tests.Handlers;

public sealed class RefundRulesTests
{
    // ---------- Each handler alone. Without a next link, "not responsible" ends as Undecided.

    [Theory]
    [InlineData(0, RefundOutcome.Undecided)]
    [InlineData(4, RefundOutcome.Undecided)]
    [InlineData(5, RefundOutcome.Rejected)]
    public void FraudCheck_RejectsFromFiveEarlierRefunds(int earlierRefunds, RefundOutcome expected)
    {
        Assert.Equal(expected, new FraudCheck().Handle(Request(100m, earlierRefunds: earlierRefunds)).Outcome);
    }

    [Theory]
    [InlineData(500, 30, RefundOutcome.Approved)]
    [InlineData(500.01, 30, RefundOutcome.Undecided)]
    [InlineData(500, 31, RefundOutcome.Undecided)]
    public void AutomaticApproval_NeedsASmallAndRecentRefund(decimal amount, int days, RefundOutcome expected)
    {
        Assert.Equal(expected, new AutomaticApproval().Handle(Request(amount, days)).Outcome);
    }

    [Theory]
    [InlineData(5000, RefundOutcome.Approved)]
    [InlineData(5000.01, RefundOutcome.Undecided)]
    public void StaffApproval_StopsAtTheLimit(decimal amount, RefundOutcome expected)
    {
        Assert.Equal(expected, new StaffApproval("Team lead", 5000m).Handle(Request(amount)).Outcome);
    }

    // ---------- The handlers together

    [Theory]
    [InlineData(300, 5, "Automatic")]
    [InlineData(300, 60, "Team lead")]
    [InlineData(5000, 5, "Team lead")]
    [InlineData(20000, 5, "Manager")]
    public void FullChain_IsDecidedByTheFirstWhoMay(decimal amount, int days, string expectedDecider)
    {
        var decision = FullChain().Handle(Request(amount, days));

        Assert.Equal(RefundOutcome.Approved, decision.Outcome);
        Assert.StartsWith(expectedDecider, decision.Reason);
    }

    [Fact]
    public void FullChain_LeavesVeryLargeRefundsUndecided()
    {
        Assert.Equal(RefundOutcome.Undecided, FullChain().Handle(Request(50_000.01m)).Outcome);
    }

    [Fact]
    public void Order_Matters()
    {
        var suspicious = Request(100m, earlierRefunds: 7);

        var fraudCheckFirst = new FraudCheck(new AutomaticApproval());
        var fraudCheckLast = new AutomaticApproval(new FraudCheck());

        Assert.Equal(RefundOutcome.Rejected, fraudCheckFirst.Handle(suspicious).Outcome);
        Assert.Equal(RefundOutcome.Approved, fraudCheckLast.Handle(suspicious).Outcome); // the check is never reached
    }

    // ---------- Input rules

    [Fact]
    public void StaffApproval_RejectsInvalidValues()
    {
        Assert.Throws<ArgumentException>("role", () => new StaffApproval(" ", 1m));
        Assert.Throws<ArgumentOutOfRangeException>("limit", () => new StaffApproval("Manager", 0m));
    }

    [Fact]
    public void RefundRequest_RejectsInvalidValues()
    {
        Assert.Throws<ArgumentOutOfRangeException>("orderId", () => new RefundRequest(0, 1m, 0, 0));
        Assert.Throws<ArgumentOutOfRangeException>("amount", () => new RefundRequest(1, 0m, 0, 0));
        Assert.Throws<ArgumentOutOfRangeException>("daysSincePurchase", () => new RefundRequest(1, 1m, -1, 0));
        Assert.Throws<ArgumentOutOfRangeException>("earlierRefunds", () => new RefundRequest(1, 1m, 0, -1));
    }

    private static RefundHandler FullChain() =>
        new FraudCheck(
            new AutomaticApproval(
                new StaffApproval("Team lead", 5_000m,
                    new StaffApproval("Manager", 50_000m))));

    private static RefundRequest Request(decimal amount, int days = 0, int earlierRefunds = 0)
        => new(1001, amount, days, earlierRefunds);
}
