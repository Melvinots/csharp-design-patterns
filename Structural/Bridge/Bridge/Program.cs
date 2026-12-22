using Bridge.Channels;
using Bridge.Delivery;
using Bridge.Notifications;
using Shared;

DemoConsole.Title("Bridge Pattern: Notifications Across Channels");

// Simulated customer preferences.
var customers = new[]
{
    (Name: "Alice", Recipient: "alice@example.com", PreferredChannel: "Email"),
    (Name: "Bob", Recipient: "+639171234567", PreferredChannel: "SMS"),
    (Name: "Charlie", Recipient: "device-123", PreferredChannel: "Push"),
    (Name: "Dana", Recipient: "#orders", PreferredChannel: "Slack")
};

foreach (var customer in customers)
{
    var sink = new InMemoryDeliverySink();

    // Pick the channel in one place, at runtime. Nothing below knows which one it got.
    INotificationChannel channel = customer.PreferredChannel switch
    {
        "Email" => new EmailChannel(sink),
        "SMS" => new SmsChannel(sink),
        "Push" => new PushChannel(sink),
        "Slack" => new SlackChannel(sink),
        _ => throw new InvalidOperationException("Unsupported channel.")
    };

    Notification[] notifications =
    [
        new OrderShipped(1001, "DHL", channel),
        new PaymentFailed(1002, 1250.50m, channel),
        new Promo("SAVE20", 20, channel)
    ];

    DemoConsole.Section($"{customer.Name} ({customer.PreferredChannel})");

    foreach (var notification in notifications)
    {
        await notification.SendAsync(customer.Recipient);
    }

    Show(sink);
}

DemoConsole.Section("HTML in the body: email encodes it");

var securitySink = new InMemoryDeliverySink();
var securityPromo = new Promo("<script>alert('hello')</script>", 10, new EmailChannel(securitySink));

await securityPromo.SendAsync("security@example.com");

Show(securitySink);

DemoConsole.WaitForExit();

static void Show(InMemoryDeliverySink sink)
{
    foreach (var delivery in sink.Deliveries)
    {
        DemoConsole.Info("Recipient", delivery.Recipient);
        DemoConsole.Info("Title", delivery.Title ?? "(part of the body)");
        DemoConsole.Info("Body", delivery.Body);
        Console.WriteLine();
    }
}
