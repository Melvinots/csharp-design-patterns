namespace Singleton.Catalog
{
    /// <summary>
    /// SIMULATED: a list in memory instead of a database. Counts its loads, because in a real
    /// store each one would be slow.
    /// </summary>
    public sealed class SimulatedProductLoader : IProductLoader
    {
        private readonly List<Product> _products =
        [
            new(1, "Keyboard", 1500m),
            new(2, "Mouse", 500m),
            new(3, "Monitor", 8500m)
        ];

        public int LoadCount { get; private set; }

        /// <summary>Set to true to simulate a database that is not available.</summary>
        public bool IsOffline { get; set; }

        /// <summary>Changes the source only. A catalog shows the new price after its next refresh.</summary>
        public void ChangePrice(int productId, decimal newPrice)
        {
            ArgumentOutOfRangeException.ThrowIfNegative(newPrice);

            var index = _products.FindIndex(product => product.Id == productId);

            if (index < 0)
            {
                throw new ArgumentException($"There is no product with id {productId}.", nameof(productId));
            }

            _products[index] = _products[index] with { Price = newPrice };
        }

        public Task<IReadOnlyList<Product>> LoadAllAsync(CancellationToken ct)
        {
            ct.ThrowIfCancellationRequested();

            if (IsOffline)
            {
                throw new InvalidOperationException("The product database is not available.");
            }

            LoadCount++;

            // A copy, so a later price change does not reach a catalog that already loaded.
            return Task.FromResult<IReadOnlyList<Product>>(_products.ToArray());
        }
    }
}
