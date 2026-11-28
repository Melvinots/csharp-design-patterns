
namespace FactoryMethod.Payments
{
    /// <summary>
    /// Represents the result of a payment processing operation.
    /// </summary>
    /// <param name="IsSuccess">Indicates whether the payment was successfully processed.</param>
    /// <param name="Status">The payment provider's transaction status.</param>
    /// <param name="ErrorMessage">The error message if the payment failed.</param>
    /// <param name="IsDeferred">Indicates whether payment is deferred, such as Cash on Delivery.</param>
    public record PaymentResult(bool IsSuccess, PaymentProviderStatus Status, string? ErrorMessage, bool IsDeferred = false);
}
