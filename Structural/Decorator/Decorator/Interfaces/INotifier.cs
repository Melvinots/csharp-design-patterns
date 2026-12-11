using Decorator.Models;

namespace Decorator.Interfaces
{
    /// <summary>
    /// The one interface every layer implements: the real sender and each decorator around it.
    /// </summary>
    public interface INotifier
    {
        /// <exception cref="Decorator.Exceptions.NotificationException">The notification is invalid (for example, no phone number). Retrying will not help.</exception>
        /// <exception cref="Decorator.Exceptions.NotificationUnavailableException">The provider is temporarily unavailable. Retrying may help.</exception>
        Task NotifyAsync(Order order, string message, CancellationToken ct = default);
    }
}
