using System.Collections.Concurrent;
using Facade.Interfaces;

namespace Facade.Services
{
    /// <summary>SIMULATED payment provider. Refunding the same charge twice refunds it only once.</summary>
    public sealed class PaymentGateway : IPaymentGateway
    {
        private readonly ConcurrentDictionary<string, byte> _refunded = new();

        public Task RefundAsync(string chargeId, CancellationToken ct)
        {
            ct.ThrowIfCancellationRequested();

            if (_refunded.TryAdd(chargeId, 0))
            {
                Console.WriteLine($"[Payment] Processing refund for {chargeId}...");
                Console.WriteLine("[Payment] Refund successful.");
            }
            else
            {
                Console.WriteLine($"[Payment] Charge {chargeId} was already refunded; nothing to do.");
            }

            return Task.CompletedTask;
        }
    }
}
