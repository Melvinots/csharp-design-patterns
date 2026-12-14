using Facade.Enums;

namespace Facade.Models
{
    public class Order
    {
        public int Id { get; set; }

        public string CustomerId { get; set; } = string.Empty;

        public OrderStatus Status { get; set; }

        public string? ChargeId { get; set; }

        public string? TrackingNumber { get; set; }

        public List<OrderLine> Lines { get; set; } = [];

        public int LoyaltyPoints { get; set; }
    }
}
