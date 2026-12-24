using Singleton.Catalog;

namespace Singleton.Shop
{
    /// <summary>Another consumer: calculates one line of a shopping cart.</summary>
    public sealed class CartLine(IProductCatalog catalog)
    {
        /// <summary>Public only so that the demo can compare the objects.</summary>
        public IProductCatalog Catalog => catalog;

        public decimal TotalFor(int productId, int quantity)
        {
            ArgumentOutOfRangeException.ThrowIfNegativeOrZero(quantity);

            var product = catalog.GetById(productId)
                ?? throw new ArgumentException($"There is no product with id {productId}.", nameof(productId));

            return product.Price * quantity;
        }
    }
}
