using Microsoft.Extensions.Logging.Abstractions;
using Moq;
using Singleton.Features.ProductCatalog;
using Singleton.Features.ProductCatalog.Interfaces;
using MsOptions = Microsoft.Extensions.Options.Options;

namespace Singleton.Tests
{
    public class ProductCatalogRefreshServiceTests
    {
        private static readonly TimeSpan Timeout = TimeSpan.FromSeconds(5);

        private static ProductCatalogRefreshService CreateService(Mock<IProductCatalog> catalog, TimeSpan interval)
            => new(
                catalog.Object,
                MsOptions.Create(new ProductCatalogOptions { RefreshInterval = interval }),
                NullLogger<ProductCatalogRefreshService>.Instance);

        [Fact]
        public async Task StartAsync_LoadsCatalogBeforeReturning()
        {
            // Arrange: a one-hour interval, so only the warm-up call can happen during this test.
            var catalog = new Mock<IProductCatalog>();
            catalog.Setup(c => c.RefreshAsync(It.IsAny<CancellationToken>())).Returns(Task.CompletedTask);
            using var service = CreateService(catalog, TimeSpan.FromHours(1));

            // Act
            await service.StartAsync(CancellationToken.None);

            // Assert: the catalog was already loaded by the time StartAsync returned.
            catalog.Verify(c => c.RefreshAsync(It.IsAny<CancellationToken>()), Times.Once());

            await service.StopAsync(CancellationToken.None);
        }

        [Fact]
        public async Task StartAsync_WhenInitialLoadFails_FailsStartup()
        {
            // Arrange
            var catalog = new Mock<IProductCatalog>();
            catalog.Setup(c => c.RefreshAsync(It.IsAny<CancellationToken>()))
                .Returns(Task.FromException(new InvalidOperationException("db down")));
            using var service = CreateService(catalog, TimeSpan.FromHours(1));

            // Act + Assert
            await Assert.ThrowsAsync<InvalidOperationException>(
                () => service.StartAsync(CancellationToken.None));
        }

        [Fact]
        public async Task PeriodicRefresh_WhenOneRefreshFails_KeepsRefreshing()
        {
            // Arrange: call 1 = warm-up (ok), call 2 = periodic (fails), calls 3 and 4 = periodic (ok).
            var calls = 0;
            var reachedFourthCall = new TaskCompletionSource();

            var catalog = new Mock<IProductCatalog>();
            catalog.Setup(c => c.RefreshAsync(It.IsAny<CancellationToken>()))
                .Returns(() =>
                {
                    var call = Interlocked.Increment(ref calls);
                    if (call >= 4)
                    {
                        reachedFourthCall.TrySetResult();
                    }

                    return call == 2
                        ? Task.FromException(new InvalidOperationException("db blip"))
                        : Task.CompletedTask;
                });

            using var service = CreateService(catalog, TimeSpan.FromMilliseconds(20));

            // Act
            await service.StartAsync(CancellationToken.None);

            // Assert: the failure on call 2 did not stop the loop.
            await reachedFourthCall.Task.WaitAsync(Timeout);

            await service.StopAsync(CancellationToken.None);
        }
    }
}
