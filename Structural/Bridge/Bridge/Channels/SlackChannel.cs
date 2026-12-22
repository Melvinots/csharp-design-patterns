using Bridge.Delivery;
using Bridge.Models;

namespace Bridge.Channels;

public sealed class SlackChannel(IChannelDeliverySink sink) : SimulatedChannel(sink)
{
    protected override ChannelDelivery CreateDelivery(string recipient, Message message)
    {
        // SIMULATED: No actual Slack message is sent. The title is bold, then a new line, then the body.
        // Slack reads <...> as links and mentions (for example <!channel>), so & < > must be escaped,
        // or the content of a message could notify a whole workspace.
        string text = $"*{Escape(message.Title)}*\n{Escape(message.Body)}";

        return new ChannelDelivery(
            Recipient: recipient,
            Title: null,
            Body: text);
    }

    // "&" first, so the "&" in "&lt;" is not escaped a second time.
    private static string Escape(string text)
        => text.Replace("&", "&amp;").Replace("<", "&lt;").Replace(">", "&gt;");
}
