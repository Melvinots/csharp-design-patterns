namespace Adapter.Exceptions
{
    /// <summary>
    /// The only exception callers need to handle from any shipping provider. Vendor-specific
    /// exceptions are translated into this one (and kept as <see cref="Exception.InnerException"/>).
    /// </summary>
    public class ShippingRateProviderException : Exception
    {
        public ShippingRateProviderException(string message)
            : base(message)
        {
        }

        public ShippingRateProviderException(string message, Exception innerException)
            : base(message, innerException)
        {
        }
    }
}
