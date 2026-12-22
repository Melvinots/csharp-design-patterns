using System.Globalization;
using Bridge.Channels;
using Bridge.Models;

namespace Bridge.Notifications;

public sealed class PaymentFailed(int orderId, decimal amount, INotificationChannel channel) : Notification(channel)
{
    protected override Message BuildMessage()
    {
        // Invariant culture: the wording must not change with the server's regional settings.
        string formattedAmount = amount.ToString("F2", CultureInfo.InvariantCulture);

        return new Message(
            title: $"Payment failed for order #{orderId}",
            body: $"We could not charge {formattedAmount}. Please update your payment method.");
    }
}
