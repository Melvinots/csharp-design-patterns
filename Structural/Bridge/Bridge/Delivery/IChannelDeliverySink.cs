namespace Bridge.Delivery;

/// <summary>Where simulated channels record what they would have sent.</summary>
public interface IChannelDeliverySink
{
    void Record(ChannelDelivery delivery);
}
