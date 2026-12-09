namespace Adapter.Models
{
    /// <summary>A shipping price in our own terms, independent of any carrier's format.</summary>
    public sealed record ShippingRate(decimal Amount, string Currency);
}
