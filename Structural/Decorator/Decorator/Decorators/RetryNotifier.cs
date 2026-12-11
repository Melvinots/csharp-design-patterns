using Decorator.Exceptions;
using Decorator.Interfaces;
using Decorator.Models;

namespace Decorator.Decorators
{
    /// <summary>
    /// Retries only <see cref="NotificationUnavailableException"/>, with a growing delay.
    /// Invalid requests (<see cref="NotificationException"/>), unexpected errors and cancellation are never retried.
    /// Only wrap operations that are safe to repeat: sending the same SMS twice is annoying, charging a card twice is not.
    /// </summary>
    public sealed class RetryNotifier : INotifier
    {
        public const int DefaultMaxAttempts = 3;

        public static readonly TimeSpan DefaultBaseDelay = TimeSpan.FromMilliseconds(200);

        private readonly INotifier _inner;
        private readonly INotificationDelay _delay;
        private readonly int _maxAttempts;
        private readonly TimeSpan _baseDelay;

        public RetryNotifier(
            INotifier inner,
            INotificationDelay delay,
            int maxAttempts = DefaultMaxAttempts,
            TimeSpan? baseDelay = null)
        {
            ArgumentNullException.ThrowIfNull(inner);
            ArgumentNullException.ThrowIfNull(delay);
            ArgumentOutOfRangeException.ThrowIfLessThan(maxAttempts, 1);

            _inner = inner;
            _delay = delay;
            _maxAttempts = maxAttempts;
            _baseDelay = baseDelay ?? DefaultBaseDelay;
        }

        public async Task NotifyAsync(Order order, string message, CancellationToken ct = default)
        {
            for (var attempt = 1; ; attempt++)
            {
                try
                {
                    await _inner.NotifyAsync(order, message, ct);
                    return;
                }
                catch (NotificationUnavailableException) when (attempt < _maxAttempts)
                {
                    await _delay.DelayAsync(_baseDelay * attempt, ct);
                }
            }
        }
    }
}
