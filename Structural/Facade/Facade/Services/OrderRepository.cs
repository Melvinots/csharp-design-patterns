using Facade.Enums;
using Facade.Interfaces;
using Facade.Models;
using System;
using System.Collections.Generic;
using System.Text;

namespace Facade.Services
{
    public class OrderRepository : IOrderRepository
    {
        private readonly Dictionary<int, Order> _orders = new();

        public OrderRepository()
        {
            // Sample paid order.
            _orders[1] = new Order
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
            };

            // Sample pending order without a shipment.
            _orders[2] = new Order
            {
                Id = 2,
                CustomerId = "CUST-002",
                Status = OrderStatus.Pending,
                ChargeId = null,
                TrackingNumber = null,
                LoyaltyPoints = 0,
                Lines =
                [
                    new OrderLine { Sku = "KEYBOARD-001", Quantity = 1 }
                ]
            };

            // Sample shipped order.
            _orders[3] = new Order
            {
                Id = 3,
                CustomerId = "CUST-003",
                Status = OrderStatus.Shipped,
                ChargeId = "CHARGE-003",
                TrackingNumber = "TRACK-003",
                LoyaltyPoints = 50
            };
        }

        public Task<Order?> GetAsync(int orderId, CancellationToken ct)
        {
            _orders.TryGetValue(orderId, out var order);

            Console.WriteLine($"[Repository] Retrieving order #{orderId}");

            return Task.FromResult(order);
        }

        public Task SaveAsync(Order order, CancellationToken ct)
        {
            _orders[order.Id] = order;

            Console.WriteLine($"[Repository] Order #{order.Id} saved.");

            return Task.CompletedTask;
        }
    }
}
