using Facade.Enums;
using Facade.Interfaces;
using Facade.Models;

namespace Facade.Tests.Fakes
{
    /// <summary>Stands in for the whole facade in controller tests: one fake instead of six.</summary>
    public sealed class FakeCancellationService : ICancellationService
    {
        public CancellationStatus StatusToReturn { get; set; } = CancellationStatus.Success;

        public (int OrderId, string Reason, CancellationToken Ct)? LastCall { get; private set; }

        public Task<CancellationResult> CancelOrderAsync(int orderId, string reason, CancellationToken ct)
        {
            LastCall = (orderId, reason, ct);

            return Task.FromResult(new CancellationResult(StatusToReturn));
        }
    }
}
