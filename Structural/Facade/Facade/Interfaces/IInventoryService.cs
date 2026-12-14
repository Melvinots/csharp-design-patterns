using Facade.Models;

namespace Facade.Interfaces
{
    public interface IInventoryService
    {
        void Restock(IEnumerable<OrderLine> lines);
    }
}
