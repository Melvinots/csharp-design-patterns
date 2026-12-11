using Decorator.Interfaces;

namespace Decorator.Infrastructure
{
    public sealed class NotificationDelay : INotificationDelay
    {
        public Task DelayAsync(TimeSpan delay, CancellationToken ct = default)
            => Task.Delay(delay, ct);
    }
}
