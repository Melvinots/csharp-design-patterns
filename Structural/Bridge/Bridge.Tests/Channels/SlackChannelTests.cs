using Bridge.Channels;
using Bridge.Delivery;
using Bridge.Models;

namespace Bridge.Tests.Channels;

public sealed class SlackChannelTests
{
    [Fact]
    public async Task Slack_BoldsTheTitle_ThenNewLine_ThenBody()
    {
        var sink = new InMemoryDeliverySink();
        var channel = new SlackChannel(sink);

        var message = new Message("Order shipped", "Your order is on its way.");

        await channel.SendAsync("#orders", message);

        var delivery = Assert.Single(sink.Deliveries);

        Assert.Equal("#orders", delivery.Recipient);
        Assert.Null(delivery.Title);
        Assert.Equal("*Order shipped*\nYour order is on its way.", delivery.Body);
    }

    [Fact]
    public async Task Slack_EscapesControlCharacters_SoContentCannotMentionEveryone()
    {
        var sink = new InMemoryDeliverySink();
        var channel = new SlackChannel(sink);

        var message = new Message("Alert & more", "<!channel> Tom & Jerry");

        await channel.SendAsync("#orders", message);

        var delivery = Assert.Single(sink.Deliveries);

        Assert.Equal("*Alert &amp; more*\n&lt;!channel&gt; Tom &amp; Jerry", delivery.Body);
        Assert.DoesNotContain("<!channel>", delivery.Body);
    }

    [Fact]
    public async Task Slack_LongBody_IsNotTruncated()
    {
        var sink = new InMemoryDeliverySink();
        var channel = new SlackChannel(sink);

        await channel.SendAsync("#orders", new Message("Title", new string('A', 500)));

        var delivery = Assert.Single(sink.Deliveries);

        // "*Title*" + new line + 500 characters.
        Assert.Equal(8 + 500, delivery.Body.Length);
    }
}
