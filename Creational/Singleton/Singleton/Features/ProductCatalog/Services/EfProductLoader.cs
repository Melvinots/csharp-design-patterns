using Microsoft.EntityFrameworkCore;
using Singleton.Data;
using Singleton.Features.ProductCatalog.Interfaces;
using Singleton.Models;

namespace Singleton.Features.ProductCatalog.Services
{
    /// <summary>
    /// Safe to register as a singleton: it never holds a DbContext, it asks the factory for a
    /// short-lived one on each call (avoiding the captive-dependency trap).
    /// </summary>
    public sealed class EfProductLoader : IProductLoader
    {
        private readonly IDbContextFactory<AppDbContext> _contextFactory;

        public EfProductLoader(IDbContextFactory<AppDbContext> contextFactory)
        {
            _contextFactory = contextFactory;
        }

        public async Task<IReadOnlyList<Product>> LoadAllAsync(CancellationToken ct)
        {
            await using var db = await _contextFactory.CreateDbContextAsync(ct);

            return await db.Products
                .AsNoTracking()
                .Select(p => new Product(p.Id, p.Name, p.Price))
                .ToListAsync(ct);
        }
    }
}
