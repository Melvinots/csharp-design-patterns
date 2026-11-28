
namespace FactoryMethod.Payments
{
    /// <summary>
    /// Concrete payment implementation for Cash on Delivery.
    /// </summary>
    public class CashOnDeliveryPayment : IPayment
    {
        public PaymentMethod Method { get; } = PaymentMethod.CashOnDelivery;

        public Task<PaymentResult> PayAsync(Order order, CancellationToken ct = default)
        {
            DemoConsole.Step("Processing", $"cash payment for order with total: {order.Total:N2}");

            return Task.FromResult(new PaymentResult(true, PaymentProviderStatus.Success, null, IsDeferred: true));
        }
    }
}
