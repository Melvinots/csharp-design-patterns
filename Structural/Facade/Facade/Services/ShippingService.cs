using System.Collections.Concurrent;
using Facade.Interfaces;

namespace Facade.Services
{
    /// <summary>SIMULATED carrier. Cancelling an already-cancelled shipment is a harmless no-op.</summary>
    public sealed class ShippingService : IShippingService
    {
        private readonly ConcurrentDictionary<string, byte> _cancelled = new();

        public Task CancelShipmentAsync(string trackingNumber, CancellationToken ct)
        {
            ct.ThrowIfCancellationRequested();

            if (_cancelled.TryAdd(trackingNumber, 0))
            {
                Console.WriteLine($"[Shipping] Cancelling shipment {trackingNumber}...");
                Console.WriteLine("[Shipping] Shipment cancelled.");
            }
            else
            {
                Console.WriteLine($"[Shipping] Shipment {trackingNumber} was already cancelled.");
            }

            return Task.CompletedTask;
        }
    }
}
