using Decorator.Exceptions;
using Decorator.Interfaces;
using Decorator.Models;

namespace Decorator.Services
{
    /// <summary>The real work: validate the request and hand it to the SMS provider. Nothing else.</summary>
    public sealed class SmsNotifier(ISmsGateway gateway) : INotifier
    {
        public async Task NotifyAsync(Order order, string message, CancellationToken ct = default)
        {
            ArgumentNullException.ThrowIfNull(order);

            if (string.IsNullOrWhiteSpace(order.PhoneNumber))
            {
                throw new NotificationException("A valid phone number is required.");
            }

            if (string.IsNullOrWhiteSpace(message))
            {
                throw new NotificationException("Notification message cannot be empty.");
            }

            await gateway.SendAsync(order.PhoneNumber, message, ct);
        }
    }
}
