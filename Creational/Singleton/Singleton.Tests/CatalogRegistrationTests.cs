using Microsoft.Extensions.DependencyInjection;
using Singleton.Catalog;
using Singleton.Shop;
using Singleton.Tests.Fakes;

namespace Singleton.Tests
{
    /// <summary>The heart of the pattern: how many catalogs exist?</summary>
    public class CatalogRegistrationTests
    {
        private readonly FakeProductLoader _loader = new() { Products = [new Product(1, "Keyboard", 1500m)] };

        [Fact]
        public void Container_ReturnsTheSameCatalog_InEveryScope()
        {
            using var provider = CreateProvider();
            using var scopeA = provider.CreateScope();
            using var scopeB = provider.CreateScope();

            var catalog = provider.GetRequiredService<IProductCatalog>();

            Assert.Same(catalog, provider.GetRequiredService<IProductCatalog>());
            Assert.Same(catalog, scopeA.ServiceProvider.GetRequiredService<IProductCatalog>());
            Assert.Same(catalog, scopeB.ServiceProvider.GetRequiredService<IProductCatalog>());
        }

        [Fact]
        public void Container_CreatesOneCatalog_ForManyThreads()
        {
            using var provider = CreateProvider();
            var received = new IProductCatalog[1000];

            Parallel.For(0, received.Length, i => received[i] = provider.GetRequiredService<IProductCatalog>());

            Assert.All(received, catalog => Assert.Same(received[0], catalog));
        }

        [Fact]
        public async Task Consumers_ShareTheCatalog_AndSeeTheSameRefresh()
        {
            using var provider = CreateProvider();
            var priceTag = provider.GetRequiredService<PriceTag>();
            var cartLine = provider.GetRequiredService<CartLine>();

            await provider.GetRequiredService<IProductCatalog>().RefreshAsync(CancellationToken.None);

            Assert.Same(priceTag.Catalog, cartLine.Catalog);
            Assert.Equal("Keyboard: 1500.00", priceTag.TextFor(1));
            Assert.Equal(3000m, cartLine.TotalFor(1, quantity: 2));
            Assert.Equal(1, _loader.CallCount);
        }

        [Fact]
        public void MissingArguments_AreRejected()
        {
            Assert.Throws<ArgumentNullException>("services", () => CatalogRegistration.AddProductCatalog(null!, _loader));
            Assert.Throws<ArgumentNullException>("loader", () => new ServiceCollection().AddProductCatalog(null!));
        }

        private ServiceProvider CreateProvider() => new ServiceCollection()
            .AddProductCatalog(_loader)
            .AddTransient<PriceTag>()
            .AddTransient<CartLine>()
            .BuildServiceProvider();
    }
}
