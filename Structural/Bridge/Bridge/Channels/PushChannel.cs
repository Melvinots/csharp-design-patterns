using Bridge.Delivery;
using Bridge.Models;

namespace Bridge.Channels;

public sealed class PushChannel(IChannelDeliverySink sink) : SimulatedChannel(sink)
{
    private const int MaxBodyLength = 100;

    protected override ChannelDelivery CreateDelivery(string recipient, Message message)
    {
        // SIMULATED: No actual push notification is sent.
        return new ChannelDelivery(
            Recipient: recipient,
            Title: message.Title,
            Body: Truncate(message.Body, MaxBodyLength));
    }
}
