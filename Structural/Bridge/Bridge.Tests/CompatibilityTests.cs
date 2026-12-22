using Bridge.Delivery;
using Bridge.Tests.Fakes;

namespace Bridge.Tests;

/// <summary>
/// The point of the pattern: any notification works with any channel,
/// and there is no class for any combination.
/// </summary>
public sealed class CompatibilityTests
{
    [Theory]
    [MemberData(nameof(TestData.Combinations), MemberType = typeof(TestData))]
    public async Task EveryNotificationWorksWithEveryChannel(string notificationName, string channelName)
    {
        var sink = new InMemoryDeliverySink();
        var channel = TestData.ChannelFactories[channelName](sink);
        var (create, expectedTitle) = TestData.NotificationFactories[notificationName];

        await create(channel).SendAsync("recipient@example.com");

        var delivery = Assert.Single(sink.Deliveries);

        Assert.Equal("recipient@example.com", delivery.Recipient);

        // Some channels carry the title separately, others fold it into the body.
        Assert.Contains(expectedTitle, delivery.Title ?? delivery.Body);
    }

    [Theory]
    [MemberData(nameof(TestData.NotificationNames), MemberType = typeof(TestData))]
    public async Task TestOnlyChannelWorksWithEveryNotification(string notificationName)
    {
        // A channel the production code has never heard of: proof that adding a channel is free.
        var fake = new FakeChannel();
        var (create, expectedTitle) = TestData.NotificationFactories[notificationName];

        await create(fake).SendAsync("test-recipient");

        Assert.Equal(1, fake.SendCount);
        Assert.Equal("test-recipient", fake.Recipient);
        Assert.Equal(expectedTitle, fake.ReceivedMessage!.Title);
    }
}
