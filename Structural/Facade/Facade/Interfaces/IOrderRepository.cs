using Facade.Models;

namespace Facade.Interfaces
{
    public interface IOrderRepository
    {
        Task<Order?> GetAsync(int orderId, CancellationToken ct);

        Task SaveAsync(Order order, CancellationToken ct);
    }
}
