namespace Singleton.Catalog
{
    public interface IProductLoader
    {
        Task<IReadOnlyList<Product>> LoadAllAsync(CancellationToken ct);
    }
}
