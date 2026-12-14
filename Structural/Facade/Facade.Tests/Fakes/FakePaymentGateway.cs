using Facade.Interfaces;

namespace Facade.Tests.Fakes
{
    public sealed class FakePaymentGateway(List<string>? callLog = null) : IPaymentGateway
    {
        public Exception? ExceptionToThrow { get; set; }

        /// <summary>Every refund request received, including repeats.</summary>
        public List<string> Refunds { get; } = [];

        public Task RefundAsync(string chargeId, CancellationToken ct)
        {
            ct.ThrowIfCancellationRequested();

            Refunds.Add(chargeId);
            callLog?.Add("payment:refund");

            return ExceptionToThrow is null
                ? Task.CompletedTask
                : Task.FromException(ExceptionToThrow);
        }
    }
}
