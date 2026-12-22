using Bridge.Delivery;
using Bridge.Models;

namespace Bridge.Channels;

public sealed class SmsChannel(IChannelDeliverySink sink) : SimulatedChannel(sink)
{
    private const int MaxLength = 160;

    protected override ChannelDelivery CreateDelivery(string recipient, Message message)
    {
        // SIMULATED: No actual SMS is sent. An SMS has no title, so it is part of the text.
        string text = $"{message.Title}: {message.Body}";

        return new ChannelDelivery(
            Recipient: recipient,
            Title: null,
            Body: Truncate(text, MaxLength));
    }
}
