using Facade.Interfaces;
using Facade.Models;

namespace Facade.Tests.Fakes
{
    public sealed class FakeInventoryService : IInventoryService
    {
        public Exception? ExceptionToThrow { get; set; }

        public List<(string Sku, int Quantity)> Restocked { get; } = [];

        public int Calls { get; private set; }

        public void Restock(IEnumerable<OrderLine> lines)
        {
            Calls++;
            Restocked.AddRange(lines.Select(l => (l.Sku, l.Quantity)));

            if (ExceptionToThrow is not null)
            {
                throw ExceptionToThrow;
            }
        }
    }
}
