using Bridge.Channels;
using Bridge.Models;

namespace Bridge.Notifications;

public sealed class Promo(string code, int percent, INotificationChannel channel) : Notification(channel)
{
    protected override Message BuildMessage()
    {
        return new Message(
            title: $"{percent}% off your next order",
            body: $"Use code {code} at checkout.");
    }
}
