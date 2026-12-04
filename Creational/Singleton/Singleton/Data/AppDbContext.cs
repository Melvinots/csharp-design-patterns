using Microsoft.EntityFrameworkCore;
using Singleton.Entities;

namespace Singleton.Data
{
    public class AppDbContext : DbContext
    {
        public AppDbContext(DbContextOptions<AppDbContext> options) : base(options)
        {
        }

        public DbSet<ProductEntity> Products => Set<ProductEntity>();
    }
}
