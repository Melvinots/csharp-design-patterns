using Microsoft.Extensions.DependencyInjection;

namespace Singleton.Catalog
{
    public static class CatalogRegistration
    {
        /// <summary>
        /// This is where "only one" is decided. The container creates the catalog once,
        /// and gives the same object to everyone who asks for <see cref="IProductCatalog"/>.
        /// </summary>
        public static IServiceCollection AddProductCatalog(this IServiceCollection services, IProductLoader loader)
        {
            ArgumentNullException.ThrowIfNull(loader);

            services.AddSingleton(loader);
            services.AddSingleton<IProductCatalog, InMemoryProductCatalog>();

            return services;
        }
    }
}
