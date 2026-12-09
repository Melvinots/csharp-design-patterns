using Adapter.Interfaces;
using Adapter.Models;

namespace Adapter.Services
{
    public sealed class CheckoutService
    {
        private readonly IShippingRateProviderFactory _providers;

        public CheckoutService(IShippingRateProviderFactory providers)
        {
            _providers = providers;
        }

        /// <exception cref="ArgumentException">A zip code is blank.</exception>
        /// <exception cref="ArgumentOutOfRangeException">The weight is not a positive, finite number.</exception>
        /// <exception cref="Adapter.Exceptions.ShippingRateProviderException">The carrier could not provide a rate.</exception>
        public async Task<ShippingRate> CalculateShippingAsync(
            Carrier carrier,
            string fromZip,
            string toZip,
            double weightKg,
            CancellationToken ct = default)
        {
            // Input rules live here, once, so every carrier behaves the same for bad input.
            // Adapters only translate; they do not decide what is valid.
            ArgumentException.ThrowIfNullOrWhiteSpace(fromZip);
            ArgumentException.ThrowIfNullOrWhiteSpace(toZip);

            if (!double.IsFinite(weightKg))
            {
                throw new ArgumentOutOfRangeException(nameof(weightKg), weightKg, "Weight must be a finite number.");
            }

            ArgumentOutOfRangeException.ThrowIfNegativeOrZero(weightKg);

            var provider = _providers.Create(carrier);

            return await provider.GetRateAsync(fromZip, toZip, weightKg, ct);
        }
    }
}
