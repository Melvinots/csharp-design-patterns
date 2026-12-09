using Adapter.Models;

namespace Adapter.Interfaces
{
    /// <summary>
    /// What checkout needs from a carrier: a price. Shaped by our needs, not by any carrier's API.
    /// </summary>
    public interface IShippingRateProvider
    {
        /// <exception cref="Adapter.Exceptions.ShippingRateProviderException">
        /// The carrier reported an error, could not be reached, or returned data we cannot understand.
        /// </exception>
        Task<ShippingRate> GetRateAsync(
            string fromZip,
            string toZip,
            double weightKg,
            CancellationToken ct = default);
    }
}
