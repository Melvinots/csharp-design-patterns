using Singleton.Models;

namespace Singleton.Features.ProductCatalog.Interfaces
{
    /// <summary>
    /// A shared, read-mostly, in-memory view of the product catalog.
    /// Safe to call from many threads at once.
    /// </summary>
    public interface IProductCatalog
    {
        /// <summary>Returns the product, or null if no product has that id.</summary>
        Product? GetById(int id);

        /// <summary>
        /// Reloads the catalog. If loading fails or is cancelled, the exception is thrown
        /// and the previously loaded data stays in place.
        /// </summary>
        Task RefreshAsync(CancellationToken ct);
    }
}
