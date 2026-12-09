using Adapter.Interfaces;
using Adapter.Models;

namespace Adapter.Tests.Fakes
{
    /// <summary>A deliberately dumb fake: it returns whatever it was given for a carrier.</summary>
    public sealed class FakeShippingRateProviderFactory : IShippingRateProviderFactory
    {
        private readonly Dictionary<Carrier, IShippingRateProvider> _providers = [];

        public FakeShippingRateProviderFactory With(Carrier carrier, IShippingRateProvider provider)
        {
            _providers[carrier] = provider;
            return this;
        }

        public IShippingRateProvider Create(Carrier carrier) => _providers[carrier];
    }
}
