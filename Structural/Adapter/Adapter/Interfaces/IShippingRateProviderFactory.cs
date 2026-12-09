using Adapter.Models;

namespace Adapter.Interfaces
{
    public interface IShippingRateProviderFactory
    {
        /// <exception cref="ArgumentOutOfRangeException">No provider is registered for the carrier.</exception>
        IShippingRateProvider Create(Carrier carrier);
    }
}
