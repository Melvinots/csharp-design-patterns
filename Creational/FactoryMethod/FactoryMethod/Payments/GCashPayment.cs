
namespace FactoryMethod.Payments
{
    /// <summary>
    /// Concrete payment implementation for GCash.
    /// </summary>
    public class GCashPayment : IPayment
    {
        public PaymentMethod Method { get; } = PaymentMethod.GCash;
        private readonly GCashGateway _gcashGateway;

        public GCashPayment(GCashGateway gcashGateway)
        {
            _gcashGateway = gcashGateway;
        }

        public async Task<PaymentResult> PayAsync(Order order, CancellationToken ct = default)
        {
            var response = await _gcashGateway.CreatePaymentAsync(order.MobileNumber, order.Total, ct);
            return new PaymentResult(response.IsSuccess, response.Status, response.ErrorMessage);
        }
    }
}
