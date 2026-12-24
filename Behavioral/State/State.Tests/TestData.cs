using State.Orders;

namespace State.Tests;

public static class TestData
{
    /// <summary>Brings a new order to a status with the same actions a real order goes through.</summary>
    public static Order OrderIn(OrderStatus status)
    {
        var order = new Order(1001, 300m);

        switch (status)
        {
            case OrderStatus.Pending:
                break;
            case OrderStatus.Paid:
                order.Pay();
                break;
            case OrderStatus.Shipped:
                order.Pay();
                order.Ship("DHL-001");
                break;
            case OrderStatus.Delivered:
                order.Pay();
                order.Ship("DHL-001");
                order.Deliver();
                break;
            case OrderStatus.Cancelled:
                order.Cancel();
                break;
            default:
                throw new ArgumentOutOfRangeException(nameof(status));
        }

        Assert.Equal(status, order.Status);
        return order;
    }

    public static void Perform(this Order order, string action)
    {
        switch (action)
        {
            case "pay": order.Pay(); break;
            case "ship": order.Ship("NEW-TRACKING"); break;
            case "deliver": order.Deliver(); break;
            case "cancel": order.Cancel(); break;
            default: throw new ArgumentOutOfRangeException(nameof(action));
        }
    }
}
