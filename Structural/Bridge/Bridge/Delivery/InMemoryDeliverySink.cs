using System.Collections.Concurrent;

namespace Bridge.Delivery;

public sealed class InMemoryDeliverySink : IChannelDeliverySink
{
    private readonly ConcurrentQueue<ChannelDelivery> _deliveries = new();

    /// <summary>A snapshot, in the order the deliveries were recorded.</summary>
    public IReadOnlyCollection<ChannelDelivery> Deliveries => _deliveries.ToArray();

    public void Record(ChannelDelivery delivery) => _deliveries.Enqueue(delivery);
}
