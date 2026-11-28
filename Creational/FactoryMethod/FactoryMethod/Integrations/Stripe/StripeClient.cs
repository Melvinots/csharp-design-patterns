
namespace FactoryMethod.Integrations.Stripe
{
    public class StripeClient
    {
        public StripeClient(string apiKey)
        {
            // Initialize with API key
        }

        public async Task<StripeClientResponse> ChargeAsync(string cardToken, decimal amount, CancellationToken ct = default)
        {
            DemoConsole.Step("Charging", $"{amount:N2} to card token: {DemoConsole.Mask(cardToken)}");

            // Simulate an API call
            await Task.Delay(1000, ct);
            return new StripeClientResponse
            {
                IsSuccess = true,
                Status = PaymentProviderStatus.Success,
                ErrorMessage = null
            };
        }
    }
}
