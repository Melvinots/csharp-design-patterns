using System.Globalization;

namespace Adapter.Vendor.Legacy
{
    /// <summary>
    /// SIMULATED third-party code. Pretend this is a vendor DLL you cannot change.
    /// Replies are "RATE:123.50|CUR:PHP" on success or "ERR:E##" on failure.
    /// </summary>
    public static class LegacyShippingRates
    {
        public static string GetRate(string fromZip, string toZip, double weightKg)
        {
            if (string.IsNullOrWhiteSpace(fromZip) ||
                string.IsNullOrWhiteSpace(toZip))
            {
                return "ERR:E01";
            }

            if (weightKg <= 0)
            {
                return "ERR:E02";
            }

            decimal rate = (decimal)weightKg * 50m;

            return $"RATE:{rate.ToString("F2", CultureInfo.InvariantCulture)}|CUR:PHP";
        }
    }
}
