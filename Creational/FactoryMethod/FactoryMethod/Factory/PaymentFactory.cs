
namespace FactoryMethod.Factory
{
    /// <summary>
    /// Selects the appropriate payment implementation based on the requested
    /// payment method, keeping payment selection centralized.
    /// </summary>
    public class PaymentFactory : IPaymentFactory
    {
        // Inject all registered payment implementations so the factory
        // can select one without hardcoding concrete payment classes.
        private readonly IEnumerable<IPayment> _payments;

        public PaymentFactory(IEnumerable<IPayment> payments)
        {
            _payments = payments;
        }

        public IPayment Create(PaymentMethod method)
        {
            return _payments.FirstOrDefault(payment => payment.Method == method)
                ?? throw new ArgumentException($"Unknown method: {method}");
        }
    }
}
