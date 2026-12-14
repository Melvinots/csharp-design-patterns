namespace Facade.Interfaces
{
    public interface IShippingService
    {
        /// <summary>
        /// Cancels a shipment. Cancelling a shipment that is already cancelled must succeed (idempotent),
        /// so a retry after a partial failure is safe.
        /// </summary>
        /// <exception cref="Facade.Exceptions.ShipmentCannotBeCancelledException">The parcel has already left.</exception>
        Task CancelShipmentAsync(string trackingNumber, CancellationToken ct);
    }
}
