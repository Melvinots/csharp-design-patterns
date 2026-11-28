
namespace FactoryMethod.Payments
{
    /// <summary>
    /// Concrete payment implementation for card payments.
    /// </summary>
    public class CardPayment : IPayment
    {
        public PaymentMethod Method { get; } = PaymentMethod.Card;
        private readonly StripeClient _stripeClient;

        public CardPayment(StripeClient client)
        {
            _stripeClient = client;
        }

        public async Task<PaymentResult> PayAsync(Order order, CancellationToken ct = default)
        {
            var response = await _stripeClient.ChargeAsync(order.CardToken, order.Total, ct);
            return new PaymentResult(response.IsSuccess, response.Status, response.ErrorMessage);
        }
    }
}
