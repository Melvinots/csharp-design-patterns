using Bridge.Channels;
using Bridge.Delivery;
using Bridge.Notifications;

namespace Bridge.Tests;

/// <summary>
/// The channels and notifications the data-driven tests run against.
/// Adding a channel or a notification to the system means adding ONE line here:
/// every combination and every contract test then covers it automatically.
/// </summary>
public static class TestData
{
    public static readonly IReadOnlyDictionary<string, Func<IChannelDeliverySink, INotificationChannel>> ChannelFactories =
        new Dictionary<string, Func<IChannelDeliverySink, INotificationChannel>>
        {
            ["Email"] = sink => new EmailChannel(sink),
            ["SMS"] = sink => new SmsChannel(sink),
            ["Push"] = sink => new PushChannel(sink),
            ["Slack"] = sink => new SlackChannel(sink),
        };

    public static readonly IReadOnlyDictionary<string, (Func<INotificationChannel, Notification> Create, string ExpectedTitle)> NotificationFactories =
        new Dictionary<string, (Func<INotificationChannel, Notification>, string)>
        {
            ["OrderShipped"] = (channel => new OrderShipped(1001, "DHL", channel), "Order #1001 has shipped"),
            ["PaymentFailed"] = (channel => new PaymentFailed(1002, 1250.50m, channel), "Payment failed for order #1002"),
            ["Promo"] = (channel => new Promo("SAVE20", 20, channel), "20% off your next order"),
        };

    public static IEnumerable<object[]> ChannelNames()
        => ChannelFactories.Keys.Select(name => new object[] { name });

    public static IEnumerable<object[]> NotificationNames()
        => NotificationFactories.Keys.Select(name => new object[] { name });

    public static IEnumerable<object[]> Combinations()
        => from notification in NotificationFactories.Keys
           from channel in ChannelFactories.Keys
           select new object[] { notification, channel };
}
