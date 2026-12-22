using System.Net;
using Bridge.Delivery;
using Bridge.Models;

namespace Bridge.Channels;

public sealed class EmailChannel(IChannelDeliverySink sink) : SimulatedChannel(sink)
{
    protected override ChannelDelivery CreateDelivery(string recipient, Message message)
    {
        // SIMULATED: No actual email is sent.
        // The title is the subject (plain text). Only the HTML body is encoded.
        string htmlBody = $"<p>{WebUtility.HtmlEncode(message.Body)}</p>";

        return new ChannelDelivery(
            Recipient: recipient,
            Title: message.Title,
            Body: htmlBody);
    }
}
