using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.DependencyInjection;
using Singleton.Entities;

namespace Singleton.Data
{
    /// <summary>
    /// Demo-only: applies migrations and seeds sample products.
    /// In production, run migrations as a separate deployment step instead of at app startup.
    /// </summary>
    public static class DatabaseInitializer
    {
        public static async Task InitializeAsync(IServiceProvider services, CancellationToken ct = default)
        {
            var factory = services.GetRequiredService<IDbContextFactory<AppDbContext>>();

            await using var db = await factory.CreateDbContextAsync(ct);
            await db.Database.MigrateAsync(ct);

            if (await db.Products.AnyAsync(ct))
            {
                return;
            }

            db.Products.AddRange(
                new ProductEntity { Name = "Keyboard", Price = 1500m },
                new ProductEntity { Name = "Mouse", Price = 500m },
                new ProductEntity { Name = "Monitor", Price = 8500m });

            await db.SaveChangesAsync(ct);
        }
    }
}
