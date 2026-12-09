using Adapter.Adapters;
using Adapter.Exceptions;
using Adapter.Models;
using Adapter.Vendor.Swift;

namespace Adapter.Tests.Adapters
{
    public class SwiftShippingRateAdapterTests
    {
        private static SwiftShippingRateAdapter AdapterReturning(Quote? quote)
            => new(_ => Task.FromResult(quote!));

        [Fact]
        public async Task GetRateAsync_ValidQuote_ReturnsShippingRate()
        {
            var adapter = AdapterReturning(new Quote { Amount = 112.50m, Currency = "PHP" });

            ShippingRate result = await adapter.GetRateAsync("1000", "4000", 2.5);

            Assert.Equal(new ShippingRate(112.50m, "PHP"), result);
        }

        [Fact]
        public async Task GetRateAsync_BuildsTheVendorRequestFromItsArguments()
        {
            ShipmentRequest? received = null;
            var adapter = new SwiftShippingRateAdapter(request =>
            {
                received = request;
                return Task.FromResult(new Quote { Amount = 1m, Currency = "PHP" });
            });

            await adapter.GetRateAsync("1000", "4000", 2.5);

            Assert.NotNull(received);
            Assert.Equal("1000", received.OriginZip);
            Assert.Equal("4000", received.DestinationZip);
            Assert.Equal(2.5, received.WeightKg);
        }

        [Fact]
        public async Task GetRateAsync_QuoteWithError_ThrowsProviderException()
        {
            var adapter = AdapterReturning(new Quote { Error = "Invalid shipment weight." });

            var exception = await Assert.ThrowsAsync<ShippingRateProviderException>(
                () => adapter.GetRateAsync("1000", "4000", 2.5));

            Assert.Contains("Invalid shipment weight.", exception.Message);
        }

        [Fact]
        public async Task GetRateAsync_NullQuote_ThrowsProviderException()
        {
            var adapter = AdapterReturning(null);

            await Assert.ThrowsAsync<ShippingRateProviderException>(
                () => adapter.GetRateAsync("1000", "4000", 2.5));
        }

        [Theory]
        [InlineData(-1, "PHP")]
        [InlineData(10, "")]
        [InlineData(10, "PH")]
        [InlineData(10, "PHPX")]
        [InlineData(10, "P1P")]
        public async Task GetRateAsync_UnusableQuoteData_ThrowsProviderException(int amount, string currency)
        {
            var adapter = AdapterReturning(new Quote { Amount = amount, Currency = currency });

            await Assert.ThrowsAsync<ShippingRateProviderException>(
                () => adapter.GetRateAsync("1000", "4000", 2.5));
        }

        [Fact]
        public async Task GetRateAsync_VendorThrows_WrapsItAndKeepsTheOriginal()
        {
            var original = new HttpRequestException("503 Service Unavailable");
            var adapter = new SwiftShippingRateAdapter(_ => Task.FromException<Quote>(original));

            var exception = await Assert.ThrowsAsync<ShippingRateProviderException>(
                () => adapter.GetRateAsync("1000", "4000", 2.5));

            Assert.Same(original, exception.InnerException);
        }

        [Fact]
        public async Task GetRateAsync_VendorThrowsSynchronously_IsAlsoWrapped()
        {
            var adapter = new SwiftShippingRateAdapter(_ => throw new TimeoutException());

            await Assert.ThrowsAsync<ShippingRateProviderException>(
                () => adapter.GetRateAsync("1000", "4000", 2.5));
        }

        [Fact]
        public async Task GetRateAsync_VendorCancellation_IsNotWrapped()
        {
            var adapter = new SwiftShippingRateAdapter(_ => Task.FromException<Quote>(new OperationCanceledException()));

            await Assert.ThrowsAnyAsync<OperationCanceledException>(
                () => adapter.GetRateAsync("1000", "4000", 2.5));
        }

        [Fact]
        public async Task GetRateAsync_AlreadyCancelled_ThrowsOperationCanceledAndSkipsTheVendor()
        {
            var vendorCalled = false;
            var adapter = new SwiftShippingRateAdapter(_ =>
            {
                vendorCalled = true;
                return Task.FromResult(new Quote { Amount = 1m, Currency = "PHP" });
            });
            using var cts = new CancellationTokenSource();
            cts.Cancel();

            await Assert.ThrowsAnyAsync<OperationCanceledException>(
                () => adapter.GetRateAsync("1000", "4000", 2.5, cts.Token));

            Assert.False(vendorCalled);
        }

        [Fact]
        public async Task GetRateAsync_SlowVendorAndCancellation_StopsWaiting()
        {
            // The vendor call never completes and takes no token; our token must still end the wait.
            var neverCompletes = new TaskCompletionSource<Quote>();
            var adapter = new SwiftShippingRateAdapter(_ => neverCompletes.Task);
            using var cts = new CancellationTokenSource(TimeSpan.FromMilliseconds(50));

            await Assert.ThrowsAnyAsync<OperationCanceledException>(
                () => adapter.GetRateAsync("1000", "4000", 2.5, cts.Token));
        }

        [Fact]
        public async Task DefaultConstructor_WithTheVendor_ReturnsTheExpectedRate()
        {
            var adapter = new SwiftShippingRateAdapter(new SwiftShip());

            ShippingRate result = await adapter.GetRateAsync("1000", "4000", 2);

            Assert.Equal(new ShippingRate(90m, "PHP"), result);
        }
    }
}
