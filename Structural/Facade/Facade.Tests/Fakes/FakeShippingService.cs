using Facade.Interfaces;

namespace Facade.Tests.Fakes
{
    public sealed class FakeShippingService(List<string>? callLog = null) : IShippingService
    {
        public Exception? ExceptionToThrow { get; set; }

        public List<string> CancelledShipments { get; } = [];

        public Task CancelShipmentAsync(string trackingNumber, CancellationToken ct)
        {
            ct.ThrowIfCancellationRequested();

            CancelledShipments.Add(trackingNumber);
            callLog?.Add("shipping:cancel");

            return ExceptionToThrow is null
                ? Task.CompletedTask
                : Task.FromException(ExceptionToThrow);
        }
    }
}
