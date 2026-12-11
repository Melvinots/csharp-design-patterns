using Decorator.Exceptions;
using Decorator.Interfaces;

namespace Decorator.Services
{
    /// <summary>
    /// SIMULATED SMS provider for the demo. Its first attempt fails with a transient error so the
    /// retry decorator has something to do.
    /// </summary>
    public sealed class ConsoleSmsGateway : ISmsGateway
    {
        private int _attempts;

        public Task SendAsync(string phoneNumber, string message, CancellationToken ct = default)
        {
            ct.ThrowIfCancellationRequested();

            var attempt = Interlocked.Increment(ref _attempts);

            Console.WriteLine($"SMS provider attempt: {attempt}");

            if (attempt == 1)
            {
                throw new NotificationUnavailableException("SMS provider is temporarily unavailable.");
            }

            Console.WriteLine($"SMS sent to {phoneNumber}: {message}");

            return Task.CompletedTask;
        }
    }
}
