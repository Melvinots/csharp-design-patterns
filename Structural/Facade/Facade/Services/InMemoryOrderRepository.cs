using System.Collections.Concurrent;
using Facade.Enums;
using Facade.Interfaces;
using Facade.Models;

namespace Facade.Services
{
    /// <summary>
    /// SIMULATED database. Like a real one it hands out a copy on every read, so changing an order in
    /// memory does nothing until <see cref="SaveAsync"/> is called. Register it as a singleton so its data
    /// survives between scopes; a real EF-based repository would be scoped.
    /// </summary>
    public sealed class InMemoryOrderRepository : IOrderRepository
    {
        private readonly ConcurrentDictionary<int, Order> _orders = new();

        public InMemoryOrderRepository()
        {
            // A paid order with a shipment that has not left yet.
            Store(new Order
            {
                Id = 1,
                CustomerId = "CUST-001",
                Status = OrderStatus.Paid,
                ChargeId = "CHARGE-001",
                TrackingNumber = "TRACK-001",
                LoyaltyPoints = 100,
                Lines =
                [
                    new OrderLine { Sku = "LAPTOP-001", Quantity = 1 },
                    new OrderLine { Sku = "MOUSE-001", Quantity = 2 }
                ]
            });

            // A pending order: no charge and no shipment yet.
            Store(new Order
            {
                Id = 2,
                CustomerId = "CUST-002",
                Status = OrderStatus.Pending,
                Lines = [new OrderLine { Sku = "KEYBOARD-001", Quantity = 1 }]
            });

            // A shipped order.
            Store(new Order
            {
                Id = 3,
                CustomerId = "CUST-003",
                Status = OrderStatus.Shipped,
                ChargeId = "CHARGE-003",
                TrackingNumber = "TRACK-003",
                LoyaltyPoints = 50
            });
        }

        public Task<Order?> GetAsync(int orderId, CancellationToken ct)
        {
            ct.ThrowIfCancellationRequested();

            Console.WriteLine($"[Repository] Retrieving order #{orderId}");

            return Task.FromResult(_orders.TryGetValue(orderId, out var order) ? Copy(order) : null);
        }

        public Task SaveAsync(Order order, CancellationToken ct)
        {
            ct.ThrowIfCancellationRequested();

            Store(order);

            Console.WriteLine($"[Repository] Order #{order.Id} saved.");

            return Task.CompletedTask;
        }

        private void Store(Order order) => _orders[order.Id] = Copy(order);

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
