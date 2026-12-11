using System.Collections.Concurrent;
using Decorator.Interfaces;
using Decorator.Models;
using Microsoft.Extensions.Logging;

namespace Decorator.Decorators
{
    /// <summary>
    /// Skips a notification that was already sent successfully for the same order and message
    /// within the last <see cref="DeduplicationWindow"/>.
    /// <para>
    /// This decorator holds state, so there must be exactly ONE instance shared by all callers
    /// (see <c>AddNotifications</c>). State is in memory: it is lost on restart and not shared between
    /// application instances. Use a shared store such as Redis if you run more than one instance.
    /// </para>
    /// </summary>
    public sealed class DeduplicatingNotifier : INotifier
    {
        public static readonly TimeSpan DeduplicationWindow = TimeSpan.FromMinutes(10);

        private static readonly TimeSpan PruneInterval = TimeSpan.FromMinutes(1);

        // A fixed set of locks shared by all keys: same key => same lock, memory use never grows.
        private const int LockCount = 64;

        private readonly INotifier _inner;
        private readonly TimeProvider _timeProvider;
        private readonly ILogger<DeduplicatingNotifier> _logger;
        private readonly ConcurrentDictionary<(int OrderId, string Message), DateTimeOffset> _sent = new();
        private readonly SemaphoreSlim[] _locks = Enumerable.Range(0, LockCount).Select(_ => new SemaphoreSlim(1, 1)).ToArray();
        private long _nextPruneTicks;

        public DeduplicatingNotifier(INotifier inner, TimeProvider timeProvider, ILogger<DeduplicatingNotifier> logger)
        {
            ArgumentNullException.ThrowIfNull(inner);
            ArgumentNullException.ThrowIfNull(timeProvider);
            ArgumentNullException.ThrowIfNull(logger);

            _inner = inner;
            _timeProvider = timeProvider;
            _logger = logger;
        }

        /// <summary>How many sent notifications are currently remembered. Exposed for tests.</summary>
        internal int TrackedNotificationCount => _sent.Count;

        public async Task NotifyAsync(Order order, string message, CancellationToken ct = default)
        {
            ArgumentNullException.ThrowIfNull(order);
            ArgumentNullException.ThrowIfNull(message);

            var key = (order.Id, message);
            var gate = _locks[(uint)key.GetHashCode() % LockCount];

            // Concurrent duplicates queue up here, so only the first one sends.
            await gate.WaitAsync(ct);

            try
            {
                var now = _timeProvider.GetUtcNow();

                if (_sent.TryGetValue(key, out var sentAt) && now - sentAt < DeduplicationWindow)
                {
                    _logger.LogInformation("Duplicate notification skipped for Order {OrderId}", order.Id);
                    return;
                }

                await _inner.NotifyAsync(order, message, ct);

                // Record only after the send succeeded, so a failed send can be tried again.
                var sentTime = _timeProvider.GetUtcNow();
                _sent[key] = sentTime;

                PruneIfDue(sentTime);
            }
            finally
            {
                gate.Release();
            }
        }

        // Without this the dictionary would keep every notification ever sent.
        private void PruneIfDue(DateTimeOffset now)
        {
            var due = Interlocked.Read(ref _nextPruneTicks);

            if (now.UtcTicks < due ||
                Interlocked.CompareExchange(ref _nextPruneTicks, (now + PruneInterval).UtcTicks, due) != due)
            {
                return; // not time yet, or another thread is already pruning
            }

            foreach (var entry in _sent)
            {
                if (now - entry.Value >= DeduplicationWindow)
                {
                    _sent.TryRemove(entry); // removes only if the value is unchanged
                }
            }
        }
    }
}
