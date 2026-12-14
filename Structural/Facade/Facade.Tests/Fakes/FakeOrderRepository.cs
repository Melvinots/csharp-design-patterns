using Facade.Interfaces;
using Facade.Models;

namespace Facade.Tests.Fakes
{
    /// <summary>
    /// Behaves like a database: it keeps its own copy of each order and hands out a fresh copy on every
    /// read, so changing an order in memory does nothing until it is saved.
    /// </summary>
    public sealed class FakeOrderRepository(List<string>? callLog = null) : IOrderRepository
    {
        private readonly Dictionary<int, Order> _store = [];

        public Exception? ExceptionOnSave { get; set; }

        public int SaveAttempts { get; private set; }

        public void Add(Order order) => _store[order.Id] = Copy(order);

        /// <summary>The order as it is actually stored, or null.</summary>
        public Order? Stored(int orderId) => _store.TryGetValue(orderId, out var order) ? Copy(order) : null;

        public Task<Order?> GetAsync(int orderId, CancellationToken ct)
        {
            ct.ThrowIfCancellationRequested();

            return Task.FromResult(_store.TryGetValue(orderId, out var order) ? Copy(order) : null);
        }

        public Task SaveAsync(Order order, CancellationToken ct)
        {
            ct.ThrowIfCancellationRequested();

            SaveAttempts++;
            callLog?.Add("orders:save");

            if (ExceptionOnSave is not null)
            {
                throw ExceptionOnSave;
            }

            _store[order.Id] = Copy(order);

            return Task.CompletedTask;
        }

        private static Order Copy(Order order) => new()
        {
            Id = order.Id,
            CustomerId = order.CustomerId,
            Status = order.Status,
            ChargeId = order.ChargeId,
            TrackingNumber = order.TrackingNumber,
            LoyaltyPoints = order.LoyaltyPoints,
            Lines = order.Lines.Select(l => new OrderLine { Sku = l.Sku, Quantity = l.Quantity }).ToList()
        };
    }
}
