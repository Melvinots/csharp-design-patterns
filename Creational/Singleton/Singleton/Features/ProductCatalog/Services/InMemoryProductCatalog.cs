using System.Collections.Frozen;
using Singleton.Features.ProductCatalog.Interfaces;
using Singleton.Models;

namespace Singleton.Features.ProductCatalog.Services
{
    /// <summary>
    /// Registered as a singleton. Thread safety comes from three rules:
    /// 1. The data is an immutable snapshot; it is never edited in place.
    /// 2. A refresh builds a complete new snapshot and swaps the reference in one step.
    /// 3. Refreshes are serialized, so two refreshes never race to publish.
    /// </summary>
    public sealed class InMemoryProductCatalog : IProductCatalog
    {
        private readonly IProductLoader _loader;
        private readonly SemaphoreSlim _refreshLock = new(1, 1);
        private FrozenDictionary<int, Product> _products = FrozenDictionary<int, Product>.Empty;

        public InMemoryProductCatalog(IProductLoader loader)
        {
            ArgumentNullException.ThrowIfNull(loader);
            _loader = loader;
        }

        public Product? GetById(int id)
        {
            // Read the field exactly once, then use the local snapshot.
            var snapshot = Volatile.Read(ref _products);

            return snapshot.TryGetValue(id, out var product) ? product : null;
        }

        public async Task RefreshAsync(CancellationToken ct)
        {
            await _refreshLock.WaitAsync(ct);

            try
            {
                // Load everything before touching the current snapshot.
                var products = await _loader.LoadAllAsync(ct);

                // Duplicate ids mean the source data is wrong. Fail loudly, keep the old snapshot,
                // and don't depend on how any particular dictionary type handles duplicate keys.
                var seenIds = new HashSet<int>();
                foreach (var product in products)
                {
                    if (!seenIds.Add(product.Id))
                    {
                        throw new InvalidOperationException(
                            $"The product loader returned duplicate product id {product.Id}.");
                    }
                }

                var snapshot = products.ToFrozenDictionary(p => p.Id);

                // Publish only after a fully successful load.
                Volatile.Write(ref _products, snapshot);
            }
            finally
            {
                _refreshLock.Release();
            }
        }
    }
}
