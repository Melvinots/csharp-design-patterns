namespace Facade.Exceptions
{
    /// <summary>
    /// The carrier refused to cancel the shipment because the parcel has already left.
    /// This is an expected business outcome, not a fault, so the facade turns it into a result.
    /// </summary>
    public class ShipmentCannotBeCancelledException : Exception
    {
        public ShipmentCannotBeCancelledException(string message)
            : base(message)
        {
        }

        public ShipmentCannotBeCancelledException(string message, Exception innerException)
            : base(message, innerException)
        {
        }
    }
}
