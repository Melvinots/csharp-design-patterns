using System.Globalization;
using Singleton.Catalog;

namespace Singleton.Shop
{
    /// <summary>A consumer: the price on a product page. It does not know that the catalog is shared.</summary>
    public sealed class PriceTag(IProductCatalog catalog)
    {
        /// <summary>Public only so that the demo can compare the objects.</summary>
        public IProductCatalog Catalog => catalog;

        public string TextFor(int productId)
            => catalog.GetById(productId) is { } product
                ? string.Create(CultureInfo.InvariantCulture, $"{product.Name}: {product.Price:F2}")
                : "Not available";
    }
}
