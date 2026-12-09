using System.Globalization;
using Adapter.Exceptions;
using Adapter.Interfaces;
using Adapter.Models;
using Adapter.Vendor.Legacy;

namespace Adapter.Adapters
{
    /// <summary>
    /// Adapts the legacy carrier's static, text-based API ("RATE:123.50|CUR:PHP" or "ERR:E17")
    /// to <see cref="IShippingRateProvider"/>.
    /// </summary>
    public sealed class LegacyShippingRateAdapter : IShippingRateProvider
    {
        private const string RatePrefix = "RATE:";
        private const string CurrencyPrefix = "CUR:";
        private const string ErrorPrefix = "ERR:";

        private readonly Func<string, string, double, string?> _getRate;

        public LegacyShippingRateAdapter() : this(LegacyShippingRates.GetRate)
        {
        }

        /// <summary>
        /// The vendor method is static and cannot be faked, so it is passed in as a delegate.
        /// Tests supply their own; production uses <see cref="LegacyShippingRates.GetRate"/>.
        /// </summary>
        public LegacyShippingRateAdapter(Func<string, string, double, string?> getRate)
        {
            ArgumentNullException.ThrowIfNull(getRate);
            _getRate = getRate;
        }

        // The vendor call is synchronous, so errors are returned as a faulted Task. Callers get the
        // same behavior as with a genuinely asynchronous provider.
        public Task<ShippingRate> GetRateAsync(
            string fromZip,
            string toZip,
            double weightKg,
            CancellationToken ct = default)
        {
            if (ct.IsCancellationRequested)
            {
                return Task.FromCanceled<ShippingRate>(ct);
            }

            try
            {
                return Task.FromResult(Parse(_getRate(fromZip, toZip, weightKg)));
            }
            catch (ShippingRateProviderException ex)
            {
                return Task.FromException<ShippingRate>(ex);
            }
            catch (Exception ex)
            {
                return Task.FromException<ShippingRate>(
                    new ShippingRateProviderException("The legacy carrier call failed.", ex));
            }
        }

        private static ShippingRate Parse(string? reply)
        {
            if (string.IsNullOrWhiteSpace(reply))
            {
                throw new ShippingRateProviderException("Legacy carrier returned an empty reply.");
            }

            if (reply.StartsWith(ErrorPrefix, StringComparison.OrdinalIgnoreCase))
            {
                throw new ShippingRateProviderException($"Legacy carrier error: {reply}");
            }

            var parts = reply.Split('|');

            if (parts.Length != 2 ||
                !parts[0].StartsWith(RatePrefix, StringComparison.Ordinal) ||
                !parts[1].StartsWith(CurrencyPrefix, StringComparison.Ordinal))
            {
                throw InvalidReply(reply);
            }

            // The carrier's format is fixed: digits with an optional '.' decimal point. Anything else
            // (thousands separators, signs, a ',' decimal) is rejected rather than guessed at.
            if (!decimal.TryParse(
                    parts[0].AsSpan(RatePrefix.Length),
                    NumberStyles.AllowDecimalPoint,
                    CultureInfo.InvariantCulture,
                    out var amount))
            {
                throw InvalidReply(reply);
            }

            return ShippingRateMapper.ToShippingRate("Legacy", amount, parts[1][CurrencyPrefix.Length..]);
        }

        private static ShippingRateProviderException InvalidReply(string reply)
            => new($"Invalid response from legacy carrier: {reply}");
    }
}
