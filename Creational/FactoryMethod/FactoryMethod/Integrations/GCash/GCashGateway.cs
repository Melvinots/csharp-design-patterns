namespace FactoryMethod.Integrations.GCash
{
    public class GCashGateway
    {
        public GCashGateway(string merchantId, string secret)
        {
            // Initialize with merchant ID and secret
        }

        public async Task<GCashGatewayResponse> CreatePaymentAsync(string mobileNumber, decimal amount, CancellationToken ct = default)
        {
            DemoConsole.Step("Creating", $"GCash payment of {amount:N2} for mobile number: {DemoConsole.Mask(mobileNumber)}");

            // Simulate an API call
            await Task.Delay(1000, ct);
            return new GCashGatewayResponse
            {
                IsSuccess = true,
                Status = PaymentProviderStatus.Success,
                ErrorMessage = null
            };
        }
    }
}
