
namespace FactoryMethod.Models
{
    public class Order
    {
        public string CardToken { get; set; } = string.Empty;
        public string MobileNumber { get; set; } = string.Empty;
        public decimal Total { get; set; }
        public OrderStatus Status { get; set; } = OrderStatus.Pending;
    }
}
