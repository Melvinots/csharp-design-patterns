using Bridge.Channels;
using Bridge.Delivery;
using Bridge.Models;

namespace Bridge.Tests.Channels;

public sealed class EmailChannelTests
{
    [Fact]
    public async Task Email_UsesTitleAsSubject_AndEncodesBody()
    {
        var sink = new InMemoryDeliverySink();
        var channel = new EmailChannel(sink);

        var message = new Message(
            "Security alert",
            "Hello <script>alert('hello')</script>");

        await channel.SendAsync("user@example.com", message);

        var delivery = Assert.Single(sink.Deliveries);

        Assert.Equal("user@example.com", delivery.Recipient);
        Assert.Equal("Security alert", delivery.Title);
        Assert.Equal(
            "<p>Hello &lt;script&gt;alert(&#39;hello&#39;)&lt;/script&gt;</p>",
            delivery.Body);

        Assert.DoesNotContain("<script>", delivery.Body);
    }

    [Fact]
    public async Task Email_Subject_IsPlainTextAndNotEncoded()
    {
        var sink = new InMemoryDeliverySink();
        var channel = new EmailChannel(sink);

        await channel.SendAsync("user@example.com", new Message("Tom & Jerry <3", "Body"));

        var delivery = Assert.Single(sink.Deliveries);

        Assert.Equal("Tom & Jerry <3", delivery.Title);
    }

    [Fact]
    public async Task Email_LongBody_IsNotTruncated()
    {
        var sink = new InMemoryDeliverySink();
        var channel = new EmailChannel(sink);

        await channel.SendAsync("user@example.com", new Message("Title", new string('A', 500)));

        var delivery = Assert.Single(sink.Deliveries);

        // 500 characters plus "<p>" and "</p>".
        Assert.Equal(507, delivery.Body.Length);
    }
}
