using Facade.Interfaces;

namespace Facade.Tests.Fakes
{
    public sealed class FakeNotifier : INotifier
    {
        public Exception? ExceptionToThrow { get; set; }

        public List<(string CustomerId, string Message)> Notifications { get; } = [];

        public int Calls { get; private set; }

        public Task NotifyAsync(string customerId, string message, CancellationToken ct)
        {
            Calls++;
            Notifications.Add((customerId, message));

            return ExceptionToThrow is null
                ? Task.CompletedTask
                : Task.FromException(ExceptionToThrow);
        }
    }
}
