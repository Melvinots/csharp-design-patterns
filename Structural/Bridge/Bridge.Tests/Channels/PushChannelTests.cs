using Bridge.Channels;
using Bridge.Delivery;
using Bridge.Models;

namespace Bridge.Tests.Channels;

public sealed class PushChannelTests
{
    [Fact]
    public async Task Push_KeepsTitleAndBodySeparate()
    {
        var sink = new InMemoryDeliverySink();
        var channel = new PushChannel(sink);

        var message = new Message("Order shipped", "Your order is on its way.");

        await channel.SendAsync("device-123", message);

        var delivery = Assert.Single(sink.Deliveries);

        Assert.Equal("device-123", delivery.Recipient);
        Assert.Equal("Order shipped", delivery.Title);
        Assert.Equal("Your order is on its way.", delivery.Body);
    }

    [Theory]
    [InlineData(100, 100, false)]
    [InlineData(101, 100, true)]
    public async Task Push_Respects100CharacterLimit(
        int inputLength,
        int expectedLength,
        bool shouldEndWithEllipsis)
    {
        var sink = new InMemoryDeliverySink();
        var channel = new PushChannel(sink);

        var message = new Message("Title", new string('A', inputLength));

        await channel.SendAsync("device-123", message);

        var delivery = Assert.Single(sink.Deliveries);

        Assert.Equal(expectedLength, delivery.Body.Length);
        Assert.Equal(shouldEndWithEllipsis, delivery.Body.EndsWith('…'));
    }

    [Fact]
    public async Task Push_LongTitle_IsNotTruncated()
    {
        var sink = new InMemoryDeliverySink();
        var channel = new PushChannel(sink);

        await channel.SendAsync("device-123", new Message(new string('T', 200), "Body"));

        var delivery = Assert.Single(sink.Deliveries);

        Assert.Equal(200, delivery.Title!.Length);
    }

    [Fact]
    public async Task Push_NeverCutsAnEmojiInHalf()
    {
        var sink = new InMemoryDeliverySink();
        var channel = new PushChannel(sink);

        // 98 characters, then an emoji (2 characters) straddling the cut after 99.
        var message = new Message("Title", new string('A', 98) + "🎉" + new string('B', 10));

        await channel.SendAsync("device-123", message);

        var delivery = Assert.Single(sink.Deliveries);

        Assert.False(TextChecks.HasBrokenSurrogate(delivery.Body));
        Assert.True(delivery.Body.Length <= 100);
        Assert.EndsWith("…", delivery.Body);
    }

    [Fact]
    public async Task Push_LeavesHtmlUntouched()
    {
        var sink = new InMemoryDeliverySink();
        var channel = new PushChannel(sink);

        await channel.SendAsync("device-123", new Message("Title", "Use <b>SAVE20</b> & save"));

        var delivery = Assert.Single(sink.Deliveries);

        Assert.Equal("Use <b>SAVE20</b> & save", delivery.Body);
    }
}
