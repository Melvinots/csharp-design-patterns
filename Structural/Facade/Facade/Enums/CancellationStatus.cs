namespace Facade.Enums
{
    public enum CancellationStatus
    {
        /// <summary>The order was cancelled.</summary>
        Success,

        /// <summary>There is no order with that id.</summary>
        NotFound,

        /// <summary>The order was already cancelled. Nothing was done.</summary>
        AlreadyCancelled,

        /// <summary>The order has shipped or been delivered. Nothing was done.</summary>
        NotCancellable,

        /// <summary>The carrier could not cancel the shipment (the parcel has left). The order was left untouched.</summary>
        ShipmentCannotBeCancelled
    }
}
