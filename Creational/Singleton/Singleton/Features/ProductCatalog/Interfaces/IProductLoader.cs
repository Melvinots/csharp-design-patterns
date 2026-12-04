using Singleton.Models;

namespace Singleton.Features.ProductCatalog.Interfaces
{
    public interface IProductLoader
    {
        Task<IReadOnlyList<Product>> LoadAllAsync(CancellationToken ct);
    }
}
