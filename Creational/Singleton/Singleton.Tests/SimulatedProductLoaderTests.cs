using Singleton.Catalog;

namespace Singleton.Tests
{
    public class SimulatedProductLoaderTests
    {
        private readonly SimulatedProductLoader _loader = new();

        [Fact]
        public async Task ChangePrice_IsVisibleInTheNextLoadOnly()
        {
            var before = await _loader.LoadAllAsync(CancellationToken.None);
            _loader.ChangePrice(1, 1750m);
            var after = await _loader.LoadAllAsync(CancellationToken.None);

            Assert.Equal(1500m, before.Single(product => product.Id == 1).Price);
            Assert.Equal(1750m, after.Single(product => product.Id == 1).Price);
            Assert.Equal(500m, after.Single(product => product.Id == 2).Price);
            Assert.Equal(2, _loader.LoadCount);
        }

        [Fact]
        public async Task Offline_FailsAndCountsNoLoad()
        {
            _loader.IsOffline = true;

            await Assert.ThrowsAsync<InvalidOperationException>(() => _loader.LoadAllAsync(CancellationToken.None));

            Assert.Equal(0, _loader.LoadCount);
        }

        [Fact]
        public async Task Cancelled_LoadsNothing()
        {
            await Assert.ThrowsAnyAsync<OperationCanceledException>(
                () => _loader.LoadAllAsync(new CancellationToken(canceled: true)));

            Assert.Equal(0, _loader.LoadCount);
        }

        [Fact]
        public void ChangePrice_RejectsUnknownProductsAndNegativePrices()
        {
            Assert.Throws<ArgumentException>("productId", () => _loader.ChangePrice(99, 1m));
            Assert.Throws<ArgumentOutOfRangeException>("newPrice", () => _loader.ChangePrice(1, -1m));
        }
    }
}
