namespace TemplateMethod.Products;

/// <summary>The products of the shop. In memory only.</summary>
public sealed class ProductCatalog
{
    private readonly SortedDictionary<string, Product> _products = new(StringComparer.Ordinal);

    public IReadOnlyCollection<Product> Products => _products.Values;

    /// <summary>Adds a product, or replaces the one with the same SKU.</summary>
    public void Save(Product product) => _products[product.Sku] = product;
}
