using Observer.Observers;
using Observer.Orders;
using Observer.Tracking;
using Shared;

DemoConsole.Title("Observer Pattern: Who Wants to Know About an Order?");

var emails = new CustomerEmails();
var loyalty = new LoyaltyProgram();
var warehouse = new WarehouseBoard();

var tracker = new OrderTracker();
var emailSubscription = tracker.Subscribe(emails);
tracker.Subscribe(loyalty);
tracker.Subscribe(warehouse);

DemoConsole.Section("One change, three different reactions");

tracker.Place(new Order(1001, "alice@example.com", 1250m));
Show("Order 1001 is placed");

tracker.UpdateStatus(1001, OrderStatus.Shipped);
Show("Order 1001 is shipped");

DemoConsole.Section("Emails are switched off, the others continue");

emailSubscription.Dispose();

tracker.UpdateStatus(1001, OrderStatus.Delivered);
Show("Order 1001 is delivered");

DemoConsole.WaitForExit();

void Show(string whatHappened)
{
    DemoConsole.Success(whatHappened);
    DemoConsole.Info("Emails sent", emails.Sent.Count);
    DemoConsole.Info("Last email", emails.Sent[^1]);
    DemoConsole.Info("Orders to pack", warehouse.OrdersToPack.Count);
    DemoConsole.Info("Alice's points", loyalty.GetPoints("alice@example.com"));
    Console.WriteLine();
}
