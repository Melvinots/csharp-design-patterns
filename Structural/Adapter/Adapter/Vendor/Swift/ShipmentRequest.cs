namespace Adapter.Vendor.Swift
{
    /// <summary>SIMULATED third-party type.</summary>
    public class ShipmentRequest
    {
        public string OriginZip { get; set; } = string.Empty;
        public string DestinationZip { get; set; } = string.Empty;
        public double WeightKg { get; set; }
    }
}
