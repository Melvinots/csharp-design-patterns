using Decorator.Interfaces;

namespace Decorator.Tests.Fakes
{
    public sealed class FakeSmsGateway : ISmsGateway
    {
        private int _attempts;

        public int Attempts => Volatile.Read(ref _attempts);

        /// <summary>Receives the 1-based attempt number; return an exception to throw it, or null to succeed.</summary>
        public Func<int, Exception?>? ExceptionToThrow { get; set; }

        public List<(string PhoneNumber, string Message)> Sent { get; } = [];

        public Task SendAsync(string phoneNumber, string message, CancellationToken ct = default)
        {
            var attempt = Interlocked.Increment(ref _attempts);

            var exception = ExceptionToThrow?.Invoke(attempt);

            if (exception is not null)
            {
                throw exception;
            }

            lock (Sent)
            {
                Sent.Add((phoneNumber, message));
            }

            return Task.CompletedTask;
        }
    }
}
