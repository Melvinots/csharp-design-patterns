using Adapter.Interfaces;
using Adapter.Models;
using Adapter.Services;
using Adapter.Tests.Fakes;
using Microsoft.Extensions.DependencyInjection;

namespace Adapter.Tests.Services
{
    public class ShippingRateProviderFactoryTests
    {
        private static (ShippingRateProviderFactory Factory, FakeShippingRateProvider Legacy, FakeShippingRateProvider Swift) Create()
        {
            var legacy = new FakeShippingRateProvider();
            var swift = new FakeShippingRateProvider();

            var services = new ServiceCollection();
            services.AddKeyedSingleton<IShippingRateProvider>(Carrier.Legacy, (_, _) => legacy);
            services.AddKeyedSingleton<IShippingRateProvider>(Carrier.Swift, (_, _) => swift);

            var provider = services.BuildServiceProvider();
            return (new ShippingRateProviderFactory(provider), legacy, swift);
        }

        [Theory]
        [InlineData(Carrier.Legacy)]
        [InlineData(Carrier.Swift)]
        public void Create_ReturnsTheProviderRegisteredForThatCarrier(Carrier carrier)
        {
            var (factory, legacy, swift) = Create();

            var result = factory.Create(carrier);

            Assert.Same(carrier == Carrier.Legacy ? legacy : swift, result);
        }

        [Fact]
        public void Create_UnknownCarrier_ThrowsArgumentOutOfRange()
        {
            var (factory, _, _) = Create();

            Assert.Throws<ArgumentOutOfRangeException>(() => factory.Create((Carrier)99));
        }

        [Fact]
        public void Create_CarrierWithNoRegistration_ThrowsArgumentOutOfRange()
        {
            var services = new ServiceCollection();
            services.AddKeyedSingleton<IShippingRateProvider>(Carrier.Legacy, (_, _) => new FakeShippingRateProvider());
            var factory = new ShippingRateProviderFactory(services.BuildServiceProvider());

            Assert.Throws<ArgumentOutOfRangeException>(() => factory.Create(Carrier.Swift));
        }
    }
}
