namespace Adapter.Vendor.Swift
{
    /// <summary>
    /// SIMULATED third-party client. Pretend this is a vendor DLL you cannot change.
    /// </summary>
    public class SwiftShip
    {
        public async Task<Quote> QuoteAsync(ShipmentRequest request)
        {
            await Task.Delay(500);   // simulated network latency

            if (request.WeightKg <= 0)
            {
                return new Quote
                {
                    Error = "Invalid shipment weight."
                };
            }

            return new Quote
            {
                Amount = (decimal)request.WeightKg * 45m,
                Currency = "PHP"
            };
        }
    }
}
