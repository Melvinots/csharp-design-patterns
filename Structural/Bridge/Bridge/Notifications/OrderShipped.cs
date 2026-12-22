using Bridge.Channels;
using Bridge.Models;

namespace Bridge.Notifications;

public sealed class OrderShipped(int orderId, string carrier, INotificationChannel channel) : Notification(channel)
{
    protected override Message BuildMessage()
    {
        return new Message(
            title: $"Order #{orderId} has shipped",
            body: $"Your order left our warehouse with {carrier}.");
    }
}
