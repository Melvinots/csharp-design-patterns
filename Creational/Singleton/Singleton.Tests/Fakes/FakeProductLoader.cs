using Singleton.Features.ProductCatalog.Interfaces;
using Singleton.Models;

namespace Singleton.Tests.Fakes
{
    /// <summary>
    /// Hand-written fake: besides returning canned data it records how many calls ran at the
    /// same time, which a Moq setup cannot express cleanly.
    /// </summary>
    public sealed class FakeProductLoader : IProductLoader
    {
        private int _callCount;
        private int _runningCalls;
        private int _maxConcurrentCalls;

        public IReadOnlyList<Product> Products { get; set; } = [];

        public bool ShouldFail { get; set; }

        public TimeSpan Delay { get; set; } = TimeSpan.Zero;

        public int CallCount => Volatile.Read(ref _callCount);

        public int MaxConcurrentCalls => Volatile.Read(ref _maxConcurrentCalls);

        public async Task<IReadOnlyList<Product>> LoadAllAsync(CancellationToken ct)
        {
            Interlocked.Increment(ref _callCount);
            var running = Interlocked.Increment(ref _runningCalls);
            RecordMax(running);

            try
            {
                if (Delay > TimeSpan.Zero)
                {
                    await Task.Delay(Delay, ct);
                }

                ct.ThrowIfCancellationRequested();

                if (ShouldFail)
                {
                    throw new InvalidOperationException("Database connection failed.");
                }

                return Products;
            }
            finally
            {
                Interlocked.Decrement(ref _runningCalls);
            }
        }

        private void RecordMax(int running)
        {
            int seen;
            while ((seen = Volatile.Read(ref _maxConcurrentCalls)) < running &&
                   Interlocked.CompareExchange(ref _maxConcurrentCalls, running, seen) != seen)
            {
            }
        }
    }
}
