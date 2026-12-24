using State.Orders;

namespace State.Tests.Orders;

/// <summary>Every status with every action: 5 allowed combinations and 15 refused ones.</summary>
public sealed class OrderTransitionTests
{
    private static readonly string[] Actions = ["pay", "ship", "deliver", "cancel"];

    private static readonly Dictionary<(OrderStatus From, string Action), OrderStatus> Allowed = new()
    {
        [(OrderStatus.Pending, "pay")] = OrderStatus.Paid,
        [(OrderStatus.Pending, "cancel")] = OrderStatus.Cancelled,
        [(OrderStatus.Paid, "ship")] = OrderStatus.Shipped,
        [(OrderStatus.Paid, "cancel")] = OrderStatus.Cancelled,
        [(OrderStatus.Shipped, "deliver")] = OrderStatus.Delivered
    };

    public static TheoryData<OrderStatus, string, OrderStatus> AllowedActions()
    {
        var data = new TheoryData<OrderStatus, string, OrderStatus>();

        foreach (var ((from, action), to) in Allowed)
            data.Add(from, action, to);

        return data;
    }

    // Everything that is not in the list above, so a new status is refused everything until it is listed.
    public static TheoryData<OrderStatus, string> RefusedActions()
    {
        var data = new TheoryData<OrderStatus, string>();

        foreach (var from in Enum.GetValues<OrderStatus>())
            foreach (var action in Actions)
                if (!Allowed.ContainsKey((from, action)))
                    data.Add(from, action);

        return data;
    }

    [Theory]
    [MemberData(nameof(AllowedActions))]
    public void AllowedAction_MovesTheOrder(OrderStatus from, string action, OrderStatus to)
    {
        var order = TestData.OrderIn(from);

        order.Perform(action);

        Assert.Equal(to, order.Status);
    }

    [Theory]
    [MemberData(nameof(RefusedActions))]
    public void RefusedAction_Throws_AndChangesNothing(OrderStatus from, string action)
    {
        var order = TestData.OrderIn(from);
        var trackingNumber = order.TrackingNumber;

        var exception = Assert.Throws<InvalidOperationException>(() => order.Perform(action));

        // The message names the action and the status, so support knows what went wrong.
        Assert.Contains(action, exception.Message);
        Assert.Contains(from.ToString(), exception.Message);
        Assert.Equal(from, order.Status);
        Assert.Equal(trackingNumber, order.TrackingNumber);
        Assert.Equal(0m, order.RefundedAmount);
    }
}
