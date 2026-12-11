using Decorator.Interfaces;
using Decorator.Models;

namespace Decorator.Tests.Fakes
{
    /// <summary>Hand-written fake that counts calls and can be told to fail or to take time.</summary>
    public sealed class FakeNotifier : INotifier
    {
        private int _callCount;

        public int CallCount => Volatile.Read(ref _callCount);

        /// <summary>Receives the 1-based call number; return an exception to throw it, or null to succeed.</summary>
        public Func<int, Exception?>? ExceptionToThrow { get; set; }

        public TimeSpan Delay { get; set; } = TimeSpan.Zero;

        public async Task NotifyAsync(Order order, string message, CancellationToken ct = default)
        {
            ct.ThrowIfCancellationRequested();

            var call = Interlocked.Increment(ref _callCount);

            if (Delay > TimeSpan.Zero)
            {
                await Task.Delay(Delay, ct);
            }

            var exception = ExceptionToThrow?.Invoke(call);

            if (exception is not null)
            {
                throw exception;
            }
        }
    }
}
