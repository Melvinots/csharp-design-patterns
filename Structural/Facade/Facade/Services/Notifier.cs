using Facade.Interfaces;

namespace Facade.Services
{
    /// <summary>SIMULATED notification channel.</summary>
    public sealed class Notifier : INotifier
    {
        public Task NotifyAsync(string customerId, string message, CancellationToken ct)
        {
            Console.WriteLine($"[Notification] To: {customerId}");
            Console.WriteLine($"[Notification] Message: {message}");

            return Task.CompletedTask;
        }
    }
}
