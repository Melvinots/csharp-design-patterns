
namespace FactoryMethod.Services
{
    /// <summary>
    /// Coordinates the checkout process by delegating payment processing
    /// to the appropriate payment implementation through the payment factory.
    /// </summary>
    public class CheckoutService
    {
        private readonly IPaymentFactory _paymentFactory;

        public CheckoutService(IPaymentFactory paymentFactory)
        {
            _paymentFactory = paymentFactory;
        }

        /// <summary>
        /// Processes an order using the selected payment method and updates
        /// the order status based on the payment result.
        /// </summary>
        /// <param name="order">The order to be paid.</param>
        /// <param name="method">The payment method to use.</param>
        /// <param name="ct">Cancellation token for the payment operation.</param>
        /// <returns>The result of the payment operation.</returns>
        public async Task<PaymentResult> PayAsync(Order order, PaymentMethod method, CancellationToken ct = default)
        {
            var payment = _paymentFactory.Create(method);
            var result = await payment.PayAsync(order, ct);

            // Deferred payments are accepted but not yet completed,
            // so the order remains pending instead of being marked as paid.
            order.Status = result switch
            {
                { IsSuccess: false } => OrderStatus.PaymentFailed,
                { IsDeferred: true } => OrderStatus.PendingPayment,
                _ => OrderStatus.Paid
            };

            return result;
        }
    }
}
