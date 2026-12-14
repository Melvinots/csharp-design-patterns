using Facade.Interfaces;
using Facade.Models;

namespace Facade.Services
{
    /// <summary>SIMULATED inventory system.</summary>
    public sealed class InventoryService : IInventoryService
    {
        public void Restock(IEnumerable<OrderLine> lines)
        {
            Console.WriteLine("[Inventory] Restocking items...");

            foreach (var line in lines)
            {
                Console.WriteLine($"[Inventory] Restocked {line.Quantity}x {line.Sku}");
            }
        }
    }
}
