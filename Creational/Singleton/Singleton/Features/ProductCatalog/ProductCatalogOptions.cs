using System.ComponentModel.DataAnnotations;

namespace Singleton.Features.ProductCatalog
{
    public sealed class ProductCatalogOptions
    {
        public const string SectionName = "ProductCatalog";

        /// <summary>How often the catalog is reloaded from the database (10 seconds to 1 day).</summary>
        [Range(typeof(TimeSpan), "00:00:10", "1.00:00:00")]
        public TimeSpan RefreshInterval { get; set; } = TimeSpan.FromMinutes(10);
    }
}
