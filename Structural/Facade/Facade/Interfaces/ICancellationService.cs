using Facade.Models;

namespace Facade.Interfaces
{
    /// <summary>The single front door for cancelling an order.</summary>
    public interface ICancellationService
    {
        /// <exception cref="ArgumentException"><paramref name="reason"/> is blank.</exception>
        /// <exception cref="InvalidOperationException">The order's data is inconsistent (for example, paid but with no charge id), so it cannot be cancelled automatically.</exception>
        Task<CancellationResult> CancelOrderAsync(int orderId, string reason, CancellationToken ct);
    }
}
