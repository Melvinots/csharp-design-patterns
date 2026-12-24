using Singleton.Catalog;
using Singleton.Shop;
using Singleton.Tests.Fakes;

namespace Singleton.Tests
{
    public class ConsumerTests
    {
        [Fact]
        public async Task PriceTag_IsTheSame_WhateverTheServerCulture()
        {
            using var culture = CultureScope.CommaDecimal();

            Assert.Equal("Mouse: 499.50", new PriceTag(await CreateCatalogAsync()).TextFor(1));
        }

        [Fact]
        public async Task UnknownProduct_IsNotAvailable_AndCannotBeInACart()
        {
            var catalog = await CreateCatalogAsync();

            Assert.Equal("Not available", new PriceTag(catalog).TextFor(99));
            Assert.Throws<ArgumentException>("productId", () => new CartLine(catalog).TotalFor(99, 1));
        }

        [Fact]
        public async Task CartLine_NeedsAPositiveQuantity()
        {
            var cartLine = new CartLine(await CreateCatalogAsync());

            Assert.Throws<ArgumentOutOfRangeException>("quantity", () => cartLine.TotalFor(1, 0));
        }

        private static async Task<IProductCatalog> CreateCatalogAsync()
        {
            var catalog = new InMemoryProductCatalog(new FakeProductLoader { Products = [new Product(1, "Mouse", 499.50m)] });
            await catalog.RefreshAsync(CancellationToken.None);
            return catalog;
        }
    }
}
