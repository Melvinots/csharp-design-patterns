using System.Globalization;
using Shared;
using State.Orders;

DemoConsole.Title("State Pattern: The Life of an Order");

DemoConsole.Section("Order 1001: from payment to delivery");

var order = new Order(1001, 1250.50m);
DemoConsole.Info("Status", order.Status);

Try("Ship", () => order.Ship("DHL-001"), order);
Try("Pay", order.Pay, order);
Try("Pay", order.Pay, order);
Try("Ship", () => order.Ship("DHL-001"), order);
Try("Cancel", order.Cancel, order);
Try("Deliver", order.Deliver, order);

DemoConsole.Info("Tracking number", order.TrackingNumber);
Console.WriteLine();

DemoConsole.Section("Cancel does something different in each state");

var unpaidOrder = new Order(1002, 300m);
Try("Cancel", unpaidOrder.Cancel, unpaidOrder);
ShowRefund(unpaidOrder);

var paidOrder = new Order(1003, 300m);
Try("Pay", paidOrder.Pay, paidOrder);
Try("Cancel", paidOrder.Cancel, paidOrder);
ShowRefund(paidOrder);

DemoConsole.WaitForExit();

static void Try(string name, Action action, Order order)
{
    try
    {
        action();
        DemoConsole.Success($"{name}: the order is now {order.Status}");
    }
    catch (InvalidOperationException ex)
    {
        DemoConsole.Failure($"{name}: {ex.Message}");
    }
}

static void ShowRefund(Order order) =>
    DemoConsole.Info("Refunded", order.RefundedAmount.ToString("F2", CultureInfo.InvariantCulture));
