using Bridge.Channels;
using Bridge.Delivery;
using Bridge.Models;

namespace Bridge.Tests.Channels;

public sealed class SmsChannelTests
{
    [Fact]
    public async Task Sms_CombinesTitleAndBody()
    {
        var sink = new InMemoryDeliverySink();
        var channel = new SmsChannel(sink);

        var message = new Message("Order shipped", "Your order is on its way.");

        await channel.SendAsync("+639171234567", message);

        var delivery = Assert.Single(sink.Deliveries);

        Assert.Equal("+639171234567", delivery.Recipient);
        Assert.Null(delivery.Title);
        Assert.Equal("Order shipped: Your order is on its way.", delivery.Body);
    }

    [Theory]
    [InlineData(160, 160, false)]
    [InlineData(161, 160, true)]
    public async Task Sms_Respects160CharacterLimit(
        int inputLength,
        int expectedLength,
        bool shouldEndWithEllipsis)
    {
        var sink = new InMemoryDeliverySink();
        var channel = new SmsChannel(sink);

        // "Title: " adds 7 characters.
        var message = new Message("Title", new string('A', inputLength - 7));

        await channel.SendAsync("12345", message);

        var delivery = Assert.Single(sink.Deliveries);

        Assert.Equal(expectedLength, delivery.Body.Length);
        Assert.Equal(shouldEndWithEllipsis, delivery.Body.EndsWith('…'));
    }

    [Fact]
    public async Task Sms_NeverCutsAnEmojiInHalf()
    {
        var sink = new InMemoryDeliverySink();
        var channel = new SmsChannel(sink);

        // "T: " is 3 characters, so the emoji (2 characters) straddles the cut after 159.
        var message = new Message("T", new string('A', 155) + "🎉" + new string('B', 10));

        await channel.SendAsync("12345", message);

        var delivery = Assert.Single(sink.Deliveries);

        Assert.False(TextChecks.HasBrokenSurrogate(delivery.Body));
        Assert.True(delivery.Body.Length <= 160);
        Assert.EndsWith("…", delivery.Body);
    }

    [Fact]
    public async Task Sms_LeavesHtmlUntouched()
    {
        var sink = new InMemoryDeliverySink();
        var channel = new SmsChannel(sink);

        await channel.SendAsync("12345", new Message("Title", "Use <b>SAVE20</b> & save"));

        var delivery = Assert.Single(sink.Deliveries);

        Assert.Equal("Title: Use <b>SAVE20</b> & save", delivery.Body);
    }
}
