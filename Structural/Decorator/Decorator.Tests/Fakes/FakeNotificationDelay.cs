using Decorator.Interfaces;

namespace Decorator.Tests.Fakes
{
    /// <summary>Records the requested delays and returns immediately.</summary>
    public sealed class FakeNotificationDelay : INotificationDelay
    {
        public int CallCount => Delays.Count;

        public List<TimeSpan> Delays { get; } = [];

        public Task DelayAsync(TimeSpan delay, CancellationToken ct = default)
        {
            ct.ThrowIfCancellationRequested();

            Delays.Add(delay);

            return Task.CompletedTask;
        }
    }
}
