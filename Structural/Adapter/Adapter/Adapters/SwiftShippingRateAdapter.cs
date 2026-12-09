using Adapter.Exceptions;
using Adapter.Interfaces;
using Adapter.Models;
using Adapter.Vendor.Swift;

namespace Adapter.Adapters
{
    /// <summary>Adapts the Swift carrier's request/quote API to <see cref="IShippingRateProvider"/>.</summary>
    public sealed class SwiftShippingRateAdapter : IShippingRateProvider
    {
        private readonly Func<ShipmentRequest, Task<Quote>> _quote;

        public SwiftShippingRateAdapter(SwiftShip client) : this(Bind(client))
        {
        }

        /// <summary>
        /// The vendor class is concrete and cannot be faked, so the call is passed in as a delegate.
        /// </summary>
        public SwiftShippingRateAdapter(Func<ShipmentRequest, Task<Quote>> quote)
        {
            ArgumentNullException.ThrowIfNull(quote);
            _quote = quote;
        }

        public async Task<ShippingRate> GetRateAsync(
            string fromZip,
            string toZip,
            double weightKg,
            CancellationToken ct = default)
        {
            ct.ThrowIfCancellationRequested();

            var request = new ShipmentRequest
            {
                OriginZip = fromZip,
                DestinationZip = toZip,
                WeightKg = weightKg
            };

            Quote? quote;

            try
            {
                // The vendor call takes no CancellationToken, so WaitAsync lets us stop waiting for it.
                quote = await _quote(request).WaitAsync(ct);
            }
            catch (Exception ex) when (ex is not (OperationCanceledException or ShippingRateProviderException))
            {
                // Translate vendor failures (HTTP errors, timeouts...) but keep the original for diagnostics.
                throw new ShippingRateProviderException("The Swift carrier call failed.", ex);
            }

            if (quote is null)
            {
                throw new ShippingRateProviderException("Swift carrier returned no quote.");
            }

            if (!string.IsNullOrEmpty(quote.Error))
            {
                throw new ShippingRateProviderException($"Swift carrier error: {quote.Error}");
            }

            return ShippingRateMapper.ToShippingRate("Swift", quote.Amount, quote.Currency);
        }

        private static Func<ShipmentRequest, Task<Quote>> Bind(SwiftShip client)
        {
            ArgumentNullException.ThrowIfNull(client);
            return client.QuoteAsync;
        }
    }
}
