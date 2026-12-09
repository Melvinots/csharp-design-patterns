using Adapter.Exceptions;
using Adapter.Models;
using Adapter.Services;
using Adapter.Tests.Fakes;

namespace Adapter.Tests.Services
{
    public class CheckoutServiceTests
    {
        private readonly FakeShippingRateProvider _legacy = new() { Rate = new ShippingRate(125m, "PHP") };
        private readonly FakeShippingRateProvider _swift = new() { Rate = new ShippingRate(112.50m, "PHP") };
        private readonly CheckoutService _service;

        public CheckoutServiceTests()
        {
            var providers = new FakeShippingRateProviderFactory()
                .With(Carrier.Legacy, _legacy)
                .With(Carrier.Swift, _swift);

            _service = new CheckoutService(providers);
        }

        [Fact]
        public async Task CalculateShippingAsync_ReturnsTheProvidersRate()
        {
            ShippingRate result = await _service.CalculateShippingAsync(Carrier.Swift, "1000", "4000", 2.5);

            Assert.Equal(new ShippingRate(112.50m, "PHP"), result);
        }

        [Fact]
        public async Task CalculateShippingAsync_UsesOnlyTheRequestedCarrier()
        {
            await _service.CalculateShippingAsync(Carrier.Legacy, "1000", "4000", 2.5);

            Assert.Single(_legacy.Calls);
            Assert.Empty(_swift.Calls);
        }

        [Fact]
        public async Task CalculateShippingAsync_ForwardsArgumentsAndCancellationToken()
        {
            using var cts = new CancellationTokenSource();

            await _service.CalculateShippingAsync(Carrier.Legacy, "1000", "4000", 2.5, cts.Token);

            var call = Assert.Single(_legacy.Calls);
            Assert.Equal(new FakeShippingRateProvider.Call("1000", "4000", 2.5, cts.Token), call);
        }

        [Fact]
        public async Task CalculateShippingAsync_ProviderFails_PropagatesTheProviderException()
        {
            var failure = new ShippingRateProviderException("carrier down");
            _legacy.ExceptionToThrow = failure;

            var exception = await Assert.ThrowsAsync<ShippingRateProviderException>(
                () => _service.CalculateShippingAsync(Carrier.Legacy, "1000", "4000", 2.5));

            Assert.Same(failure, exception);
        }

        [Theory]
        [InlineData(null, "4000")]
        [InlineData("", "4000")]
        [InlineData("   ", "4000")]
        [InlineData("1000", null)]
        [InlineData("1000", "")]
        [InlineData("1000", "   ")]
        public async Task CalculateShippingAsync_BlankZip_ThrowsAndNeverCallsAProvider(string? from, string? to)
        {
            await Assert.ThrowsAnyAsync<ArgumentException>(
                () => _service.CalculateShippingAsync(Carrier.Legacy, from!, to!, 2.5));

            Assert.Empty(_legacy.Calls);
        }

        [Theory]
        [InlineData(0)]
        [InlineData(-1)]
        [InlineData(double.NaN)]
        [InlineData(double.PositiveInfinity)]
        [InlineData(double.NegativeInfinity)]
        public async Task CalculateShippingAsync_InvalidWeight_ThrowsAndNeverCallsAProvider(double weight)
        {
            await Assert.ThrowsAsync<ArgumentOutOfRangeException>(
                () => _service.CalculateShippingAsync(Carrier.Swift, "1000", "4000", weight));

            Assert.Empty(_swift.Calls);
        }
    }
}
