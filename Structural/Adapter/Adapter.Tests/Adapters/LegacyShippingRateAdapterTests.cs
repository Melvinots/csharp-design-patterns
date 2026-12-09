using Adapter.Adapters;
using Adapter.Exceptions;
using Adapter.Models;
using Adapter.Tests.Fakes;

namespace Adapter.Tests.Adapters
{
    public class LegacyShippingRateAdapterTests
    {
        private static LegacyShippingRateAdapter AdapterReplying(string? reply)
            => new((_, _, _) => reply);

        [Fact]
        public async Task GetRateAsync_ValidReply_ReturnsShippingRate()
        {
            var adapter = AdapterReplying("RATE:123.50|CUR:PHP");

            ShippingRate result = await adapter.GetRateAsync("1000", "4000", 2.5);

            Assert.Equal(new ShippingRate(123.50m, "PHP"), result);
        }

        [Fact]
        public async Task GetRateAsync_LowerCaseCurrency_IsNormalizedToUpperCase()
        {
            var adapter = AdapterReplying("RATE:10.00|CUR:php");

            ShippingRate result = await adapter.GetRateAsync("1000", "4000", 1);

            Assert.Equal("PHP", result.Currency);
        }

        [Fact]
        public async Task GetRateAsync_PassesArgumentsToTheVendor()
        {
            (string From, string To, double Weight)? received = null;
            var adapter = new LegacyShippingRateAdapter((from, to, weight) =>
            {
                received = (from, to, weight);
                return "RATE:1.00|CUR:PHP";
            });

            await adapter.GetRateAsync("1000", "4000", 2.5);

            Assert.Equal(("1000", "4000", 2.5), received);
        }

        [Fact]
        public async Task GetRateAsync_ErrorReply_ThrowsProviderException()
        {
            var adapter = AdapterReplying("ERR:E17");

            var exception = await Assert.ThrowsAsync<ShippingRateProviderException>(
                () => adapter.GetRateAsync("1000", "4000", 2.5));

            Assert.Contains("E17", exception.Message);
        }

        [Theory]
        [InlineData(null)]
        [InlineData("")]
        [InlineData("   ")]
        [InlineData("garbage")]
        [InlineData("RATE:abc|CUR:PHP")]
        [InlineData("RATE:|CUR:PHP")]
        [InlineData("RATE:10")]
        [InlineData("RATE:10|CUR:PHP|EXTRA")]
        [InlineData("CUR:PHP|RATE:10")]
        [InlineData("RATE:-5|CUR:PHP")]
        [InlineData("RATE:1,234.50|CUR:PHP")]
        [InlineData("RATE:125,00|CUR:PHP")]
        [InlineData("RATE:10|CUR:")]
        [InlineData("RATE:10|CUR:PESO")]
        [InlineData("RATE:10|CUR:P1P")]
        public async Task GetRateAsync_UnusableReply_ThrowsProviderException(string? reply)
        {
            var adapter = AdapterReplying(reply);

            await Assert.ThrowsAsync<ShippingRateProviderException>(
                () => adapter.GetRateAsync("1000", "4000", 2.5));
        }

        [Fact]
        public async Task GetRateAsync_VendorThrows_WrapsItAndKeepsTheOriginal()
        {
            var original = new IOException("network down");
            var adapter = new LegacyShippingRateAdapter((_, _, _) => throw original);

            var exception = await Assert.ThrowsAsync<ShippingRateProviderException>(
                () => adapter.GetRateAsync("1000", "4000", 2.5));

            Assert.Same(original, exception.InnerException);
        }

        [Fact]
        public void GetRateAsync_OnError_ReturnsFaultedTaskInsteadOfThrowingSynchronously()
        {
            var adapter = AdapterReplying("ERR:E17");

            Task<ShippingRate> task = adapter.GetRateAsync("1000", "4000", 2.5);

            Assert.True(task.IsFaulted);
        }

        [Fact]
        public async Task GetRateAsync_AlreadyCancelled_ThrowsOperationCanceledAndSkipsTheVendor()
        {
            var vendorCalled = false;
            var adapter = new LegacyShippingRateAdapter((_, _, _) =>
            {
                vendorCalled = true;
                return "RATE:1.00|CUR:PHP";
            });
            using var cts = new CancellationTokenSource();
            cts.Cancel();

            await Assert.ThrowsAnyAsync<OperationCanceledException>(
                () => adapter.GetRateAsync("1000", "4000", 2.5, cts.Token));

            Assert.False(vendorCalled);
        }

        [Fact]
        public async Task GetRateAsync_OnCommaDecimalMachine_StillReadsTheRateCorrectly()
        {
            using var _ = new CultureScope(CultureScope.CommaDecimal());
            var adapter = AdapterReplying("RATE:123.50|CUR:PHP");

            ShippingRate result = await adapter.GetRateAsync("1000", "4000", 2.5);

            Assert.Equal(123.50m, result.Amount);
        }

        [Fact]
        public async Task DefaultConstructor_WithTheVendor_ReturnsTheExpectedRate()
        {
            var adapter = new LegacyShippingRateAdapter();

            ShippingRate result = await adapter.GetRateAsync("1000", "4000", 2.5);

            Assert.Equal(new ShippingRate(125.00m, "PHP"), result);
        }

        [Fact]
        public async Task DefaultConstructor_OnCommaDecimalMachine_DoesNotMisreadTheRate()
        {
            // Regression test: on such a machine this used to come back as 12500 instead of 125.00.
            using var _ = new CultureScope(CultureScope.CommaDecimal());
            var adapter = new LegacyShippingRateAdapter();

            ShippingRate result = await adapter.GetRateAsync("1000", "4000", 2.5);

            Assert.Equal(125.00m, result.Amount);
        }

        [Fact]
        public async Task DefaultConstructor_WithTheVendor_TranslatesVendorErrorCodes()
        {
            var adapter = new LegacyShippingRateAdapter();

            var exception = await Assert.ThrowsAsync<ShippingRateProviderException>(
                () => adapter.GetRateAsync("1000", "4000", 0));

            Assert.Contains("E02", exception.Message);
        }
    }
}
