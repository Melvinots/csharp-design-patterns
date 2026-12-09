namespace Adapter.Vendor.Swift
{
    /// <summary>SIMULATED third-party type.</summary>
    public class Quote
    {
        public decimal Amount { get; set; }
        public string Currency { get; set; } = string.Empty;
        public string? Error { get; set; }
    }
}
