using Adapter.Exceptions;
using Adapter.Models;

namespace Adapter.Adapters
{
    /// <summary>
    /// Turns carrier data into our <see cref="ShippingRate"/>, rejecting values no real carrier
    /// should send. Translation only: no pricing or business rules live here.
    /// </summary>
    internal static class ShippingRateMapper
    {
        public static ShippingRate ToShippingRate(string carrierName, decimal amount, string? currency)
        {
            if (amount < 0)
            {
                throw new ShippingRateProviderException(
                    $"{carrierName} carrier returned a negative rate ({amount}).");
            }

            if (currency is not { Length: 3 } || !currency.All(char.IsAsciiLetter))
            {
                throw new ShippingRateProviderException(
                    $"{carrierName} carrier returned an invalid currency code ('{currency}').");
            }

            return new ShippingRate(amount, currency.ToUpperInvariant());
        }
    }
}
