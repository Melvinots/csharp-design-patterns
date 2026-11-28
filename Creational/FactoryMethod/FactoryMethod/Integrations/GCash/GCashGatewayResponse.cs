namespace FactoryMethod.Integrations.GCash
{
    public class GCashGatewayResponse
    {
        public bool IsSuccess { get; set; } = false;
        public PaymentProviderStatus Status { get; set; } = PaymentProviderStatus.Unknown;
        public string? ErrorMessage { get; set; }
    }
}
