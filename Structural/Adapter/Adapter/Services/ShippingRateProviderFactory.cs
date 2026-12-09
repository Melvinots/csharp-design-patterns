using Adapter.Interfaces;
using Adapter.Models;
using Microsoft.Extensions.DependencyInjection;

namespace Adapter.Services
{
    /// <summary>
    /// Chooses which adapter to use. DI builds the adapters; this class only selects one by key.
    /// (Resolving from IServiceProvider is acceptable here because selection is this class's whole job.)
    /// </summary>
    public sealed class ShippingRateProviderFactory : IShippingRateProviderFactory
    {
        private readonly IServiceProvider _services;

        public ShippingRateProviderFactory(IServiceProvider services)
        {
            _services = services;
        }

        public IShippingRateProvider Create(Carrier carrier)
            => _services.GetKeyedService<IShippingRateProvider>(carrier)
               ?? throw new ArgumentOutOfRangeException(
                   nameof(carrier), carrier, "No shipping rate provider is registered for this carrier.");
    }
}
