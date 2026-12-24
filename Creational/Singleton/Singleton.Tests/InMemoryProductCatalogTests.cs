using Singleton.Catalog;
using Singleton.Tests.Fakes;

namespace Singleton.Tests
{
    public class InMemoryProductCatalogTests
    {
        [Fact]
        public void Catalog_NeedsALoader()
        {
            Assert.Throws<ArgumentNullException>("loader", () => new InMemoryProductCatalog(null!));
        }

        [Fact]
        public async Task GetById_AfterRefresh_ReturnsProduct()
        {
            // Arrange
            var loader = new FakeProductLoader
            {
                Products =
                [
                    new Product(1, "Keyboard", 1500m),
                    new Product(2, "Mouse", 500m)
                ]
            };
            var catalog = new InMemoryProductCatalog(loader);

            // Act
            await catalog.RefreshAsync(CancellationToken.None);
            var result = catalog.GetById(1);

            // Assert
            Assert.NotNull(result);
            Assert.Equal("Keyboard", result.Name);
            Assert.Equal(1500m, result.Price);
        }

        [Fact]
        public void GetById_BeforeFirstRefresh_ReturnsNull()
        {
            var catalog = new InMemoryProductCatalog(new FakeProductLoader());

            Assert.Null(catalog.GetById(1));
        }

        [Fact]
        public async Task GetById_UnknownId_ReturnsNull()
        {
            var loader = new FakeProductLoader { Products = [new Product(1, "Keyboard", 1500m)] };
            var catalog = new InMemoryProductCatalog(loader);
            await catalog.RefreshAsync(CancellationToken.None);

            Assert.Null(catalog.GetById(999));
        }

        [Fact]
        public async Task RefreshAsync_WithNewData_ReplacesSnapshot()
        {
            // Arrange
            var loader = new FakeProductLoader
            {
                Products = [new Product(1, "Keyboard", 1500m), new Product(2, "Mouse", 500m)]
            };
            var catalog = new InMemoryProductCatalog(loader);
            await catalog.RefreshAsync(CancellationToken.None);

            // Act: product 2 is removed, product 1 changes price, product 3 is new.
            loader.Products = [new Product(1, "Keyboard", 1750m), new Product(3, "Monitor", 8500m)];
            await catalog.RefreshAsync(CancellationToken.None);

            // Assert
            Assert.Equal(1750m, catalog.GetById(1)!.Price);
            Assert.Null(catalog.GetById(2));
            Assert.Equal("Monitor", catalog.GetById(3)!.Name);
        }

        [Fact]
        public async Task RefreshAsync_WhenLoadingFails_KeepsOldData()
        {
            // Arrange
            var loader = new FakeProductLoader { Products = [new Product(1, "Keyboard", 1500m)] };
            var catalog = new InMemoryProductCatalog(loader);
            await catalog.RefreshAsync(CancellationToken.None);

            loader.ShouldFail = true;

            // Act
            await Assert.ThrowsAsync<InvalidOperationException>(
                () => catalog.RefreshAsync(CancellationToken.None));

            // Assert
            var result = catalog.GetById(1);
            Assert.NotNull(result);
            Assert.Equal("Keyboard", result.Name);
        }

        [Fact]
        public async Task RefreshAsync_WhenCancelled_KeepsOldData()
        {
            // Arrange
            var loader = new FakeProductLoader { Products = [new Product(1, "Keyboard", 1500m)] };
            var catalog = new InMemoryProductCatalog(loader);
            await catalog.RefreshAsync(CancellationToken.None);

            loader.Products = [new Product(1, "Keyboard", 9999m)];
            loader.Delay = TimeSpan.FromSeconds(30);
            using var cts = new CancellationTokenSource(TimeSpan.FromMilliseconds(50));

            // Act
            await Assert.ThrowsAnyAsync<OperationCanceledException>(() => catalog.RefreshAsync(cts.Token));

            // Assert
            Assert.Equal(1500m, catalog.GetById(1)!.Price);
        }

        [Fact]
        public async Task RefreshAsync_WithDuplicateIds_ThrowsAndKeepsOldData()
        {
            // Arrange
            var loader = new FakeProductLoader { Products = [new Product(1, "Keyboard", 1500m)] };
            var catalog = new InMemoryProductCatalog(loader);
            await catalog.RefreshAsync(CancellationToken.None);

            loader.Products = [new Product(1, "Keyboard", 1m), new Product(1, "Duplicate", 2m)];

            // Act + Assert
            await Assert.ThrowsAsync<InvalidOperationException>(
                () => catalog.RefreshAsync(CancellationToken.None));

            Assert.Equal("Keyboard", catalog.GetById(1)!.Name);
            Assert.Equal(1500m, catalog.GetById(1)!.Price);
        }

        [Fact]
        public async Task RefreshAsync_CalledConcurrently_RunsLoadsOneAtATime()
        {
            // Arrange
            var loader = new FakeProductLoader
            {
                Products = [new Product(1, "Keyboard", 1500m)],
                Delay = TimeSpan.FromMilliseconds(30)
            };
            var catalog = new InMemoryProductCatalog(loader);

            // Act
            await Task.WhenAll(Enumerable.Range(0, 5).Select(_ => catalog.RefreshAsync(CancellationToken.None)));

            // Assert
            Assert.Equal(5, loader.CallCount);
            Assert.Equal(1, loader.MaxConcurrentCalls);
        }

        [Fact]
        public async Task GetById_WhileRefreshing_NeverSeesMissingOrTornData()
        {
            // Arrange: two full versions of the catalog that differ only in price.
            const int productCount = 50;
            const long minimumReadsDuringRefresh = 10_000;
            var giveUpAfter = TimeSpan.FromSeconds(10); // safety cap so the test can never hang

            var versionA = Enumerable.Range(1, productCount).Select(i => new Product(i, $"P{i}", 1m)).ToList();
            var versionB = Enumerable.Range(1, productCount).Select(i => new Product(i, $"P{i}", 2m)).ToList();

            var loader = new FakeProductLoader { Products = versionA };
            var catalog = new InMemoryProductCatalog(loader);
            await catalog.RefreshAsync(CancellationToken.None);

            using var stopReaders = new CancellationTokenSource();
            var readersRunning = new TaskCompletionSource();
            long reads = 0;
            long bad = 0;

            var readers = Enumerable.Range(0, 4).Select(_ => Task.Run(() =>
            {
                while (!stopReaders.IsCancellationRequested)
                {
                    for (var id = 1; id <= productCount; id++)
                    {
                        var product = catalog.GetById(id);
                        Interlocked.Increment(ref reads);

                        // A product must never vanish or hold a half-written value mid-refresh.
                        if (product is null || (product.Price != 1m && product.Price != 2m))
                        {
                            Interlocked.Increment(ref bad);
                        }
                    }

                    readersRunning.TrySetResult();
                }
            })).ToArray();

            // Don't start refreshing until the readers are really reading, otherwise the test proves nothing.
            await readersRunning.Task.WaitAsync(TimeSpan.FromSeconds(5));
            var readsBefore = Interlocked.Read(ref reads);

            // Act: keep swapping snapshots until the readers have done plenty of reads alongside us.
            // Yielding on every pass gives the reader threads CPU time even on a small CI machine.
            var refreshes = 0;
            var clock = System.Diagnostics.Stopwatch.StartNew();
            while (Interlocked.Read(ref reads) - readsBefore < minimumReadsDuringRefresh && clock.Elapsed < giveUpAfter)
            {
                loader.Products = refreshes % 2 == 0 ? versionB : versionA;
                await catalog.RefreshAsync(CancellationToken.None);
                refreshes++;
                await Task.Yield();
            }

            var readsDuringRefresh = Interlocked.Read(ref reads) - readsBefore;
            stopReaders.Cancel();
            await Task.WhenAll(readers);

            // Assert
            Assert.True(readsDuringRefresh >= minimumReadsDuringRefresh);
            Assert.Equal(0L, Interlocked.Read(ref bad));
        }
    }
}
