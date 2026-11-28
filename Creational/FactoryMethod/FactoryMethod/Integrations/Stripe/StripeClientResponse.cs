namespace FactoryMethod.Integrations.Stripe
{
    public class StripeClientResponse
    {
        public bool IsSuccess { get; set; } = false;
        public PaymentProviderStatus Status { get; set; } = PaymentProviderStatus.Unknown;
        public string? ErrorMessage { get; set; }
    }
}
