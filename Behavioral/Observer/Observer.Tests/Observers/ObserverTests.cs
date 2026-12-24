using Observer.Observers;
using Observer.Orders;
using Observer.Tracking;

namespace Observer.Tests.Observers;

/// <summary>Each observer is tested on its own, by handing it messages directly. No tracker is needed.</summary>
public sealed class ObserverTests
{
    [Fact]
    public void CustomerEmails_SendsOneEmailPerChange()
    {
        var emails = new CustomerEmails();

        emails.OnStatusChanged(Change(1001, OrderStatus.Placed));
        emails.OnStatusChanged(Change(1001, OrderStatus.Shipped));

        Assert.Equal(
            ["To alice@example.com: order 1001 is Placed", "To alice@example.com: order 1001 is Shipped"],
            emails.Sent);
    }

    [Fact]
    public void LoyaltyProgram_GivesPointsOnlyWhenDelivered()
    {
        var loyalty = new LoyaltyProgram();

        loyalty.OnStatusChanged(Change(1001, OrderStatus.Placed));
        loyalty.OnStatusChanged(Change(1001, OrderStatus.Shipped));
        Assert.Equal(0, loyalty.GetPoints("alice@example.com"));

        loyalty.OnStatusChanged(Change(1001, OrderStatus.Delivered));
        Assert.Equal(12, loyalty.GetPoints("alice@example.com")); // 1299.99 is 12 full hundreds
    }

    [Fact]
    public void LoyaltyProgram_AddsUpPerCustomer()
    {
        var loyalty = new LoyaltyProgram();

        loyalty.OnStatusChanged(Change(1001, OrderStatus.Delivered));
        loyalty.OnStatusChanged(Change(1002, OrderStatus.Delivered));

        Assert.Equal(24, loyalty.GetPoints("alice@example.com"));
        Assert.Equal(0, loyalty.GetPoints("bob@example.com"));
    }

    [Fact]
    public void WarehouseBoard_ShowsOrdersUntilTheyAreShipped()
    {
        var board = new WarehouseBoard();

        board.OnStatusChanged(Change(1001, OrderStatus.Placed));
        board.OnStatusChanged(Change(1002, OrderStatus.Placed));
        Assert.Equal([1001, 1002], board.OrdersToPack);

        board.OnStatusChanged(Change(1001, OrderStatus.Shipped));
        Assert.Equal([1002], board.OrdersToPack);

        board.OnStatusChanged(Change(1001, OrderStatus.Delivered));
        Assert.Equal([1002], board.OrdersToPack);
    }

    private static OrderStatusChanged Change(int orderId, OrderStatus status)
        => new(new Order(orderId, "alice@example.com", 1299.99m), status);
}
