namespace Facade.Interfaces
{
    public interface IPaymentGateway
    {
        /// <summary>
        /// Refunds a charge. Refunding the same charge id again must NOT refund twice (idempotent): the
        /// facade may call this again when a later step failed and the client retried.
        /// </summary>
        Task RefundAsync(string chargeId, CancellationToken ct);
    }
}
