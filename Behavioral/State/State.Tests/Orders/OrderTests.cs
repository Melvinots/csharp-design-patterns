using State.Orders;

namespace State.Tests.Orders;

public sealed class OrderTests
{
    [Fact]
    public void NewOrder_IsPending()
    {
        var order = new Order(1001, 300m);

        Assert.Equal(1001, order.Id);
        Assert.Equal(300m, order.Total);
        Assert.Equal(OrderStatus.Pending, order.Status);
        Assert.Null(order.TrackingNumber);
        Assert.Equal(0m, order.RefundedAmount);
    }

    [Theory]
    [InlineData(OrderStatus.Pending, 0)]
    [InlineData(OrderStatus.Paid, 300)]
    public void Cancel_RefundsOnlyWhatWasPaid(OrderStatus from, decimal expectedRefund)
    {
        var order = TestData.OrderIn(from);

        order.Cancel();

        Assert.Equal(expectedRefund, order.RefundedAmount);
    }

    [Fact]
    public void Ship_StoresTheTrackingNumber()
    {
        var order = TestData.OrderIn(OrderStatus.Paid);

        order.Ship("DHL-001");

        Assert.Equal("DHL-001", order.TrackingNumber);
    }

    [Theory]
    [InlineData(null)]
    [InlineData("")]
    [InlineData(" ")]
    public void Ship_WithoutTrackingNumber_Throws_AndTheOrderStaysPaid(string? trackingNumber)
    {
        var order = TestData.OrderIn(OrderStatus.Paid);

        Assert.ThrowsAny<ArgumentException>(() => order.Ship(trackingNumber!));

        Assert.Equal(OrderStatus.Paid, order.Status);
    }

    [Fact]
    public void Orders_DoNotShareTheirState()
    {
        var first = new Order(1001, 300m);
        var second = new Order(1002, 300m);

        first.Pay();

        Assert.Equal(OrderStatus.Paid, first.Status);
        Assert.Equal(OrderStatus.Pending, second.Status);
    }

    [Theory]
    [InlineData(0)]
    [InlineData(-1)]
    public void Order_RejectsInvalidIdAndTotal(int value)
    {
        Assert.Throws<ArgumentOutOfRangeException>("id", () => new Order(value, 300m));
        Assert.Throws<ArgumentOutOfRangeException>("total", () => new Order(1001, value));
    }
}
