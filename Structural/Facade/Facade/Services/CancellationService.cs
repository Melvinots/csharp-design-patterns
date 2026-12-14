using Facade.Enums;
using Facade.Exceptions;
using Facade.Interfaces;
using Facade.Models;
using Microsoft.Extensions.Logging;

namespace Facade.Services
{
    /// <summary>
    /// The facade: callers ask for "cancel this order" and this class owns the sequence of steps across
    /// six subsystems, and what happens when one of them fails. It contains no business rules of its own
    /// beyond the cancellation workflow.
    /// </summary>
    public sealed class CancellationService : ICancellationService
    {
        private readonly IOrderRepository _orders;
        private readonly IShippingService _shipping;
        private readonly IPaymentGateway _payments;
        private readonly IInventoryService _inventory;
        private readonly ILoyaltyService _loyalty;
        private readonly INotifier _notifier;
        private readonly ILogger<CancellationService> _logger;

        public CancellationService(
            IOrderRepository orders,
            IShippingService shipping,
            IPaymentGateway payments,
            IInventoryService inventory,
            ILoyaltyService loyalty,
            INotifier notifier,
            ILogger<CancellationService> logger)
        {
            _orders = orders;
            _shipping = shipping;
            _payments = payments;
            _inventory = inventory;
            _loyalty = loyalty;
            _notifier = notifier;
            _logger = logger;
        }

        public async Task<CancellationResult> CancelOrderAsync(int orderId, string reason, CancellationToken ct)
        {
            ArgumentException.ThrowIfNullOrWhiteSpace(reason);

            // 1. Load the order and decide whether it can be cancelled at all.
            var order = await _orders.GetAsync(orderId, ct);

            if (order is null)
            {
                return CancellationResult.NotFound();
            }

            if (order.Status == OrderStatus.Cancelled)
            {
                return CancellationResult.AlreadyCancelled();   // safe to call twice: no refund, no side effects
            }

            if (order.Status is OrderStatus.Shipped or OrderStatus.Delivered)
            {
                return CancellationResult.NotCancellable();
            }

            var hasCharge = !string.IsNullOrWhiteSpace(order.ChargeId);

            // A paid order with no charge id can never be refunded. Stop before touching anything,
            // rather than "cancel" it and leave the customer out of pocket.
            if (order.Status == OrderStatus.Paid && !hasCharge)
            {
                _logger.LogCritical("Order {OrderId} is marked as paid but has no charge id. It cannot be cancelled automatically.", order.Id);

                throw new InvalidOperationException(
                    $"Order {order.Id} is marked as paid but has no charge id, so it cannot be refunded automatically.");
            }

            // 2. Cancel the shipment FIRST. It is the step that can be refused (the parcel may have left),
            //    and nothing irreversible has happened yet, so a refusal leaves the order exactly as it was.
            if (!string.IsNullOrWhiteSpace(order.TrackingNumber))
            {
                try
                {
                    await _shipping.CancelShipmentAsync(order.TrackingNumber, ct);
                }
                catch (ShipmentCannotBeCancelledException ex)
                {
                    _logger.LogWarning(ex, "Order {OrderId} was not cancelled: its shipment can no longer be cancelled.", order.Id);

                    return CancellationResult.ShipmentCannotBeCancelled();
                }
            }

            // 3. Refund SECOND. Money going back to the customer is the point of no return, so it comes
            //    only after the step that can say no has said yes.
            if (hasCharge)
            {
                await _payments.RefundAsync(order.ChargeId!, ct);
            }

            // 4. Record the cancellation. If this fails after a refund, the order and the money disagree:
            //    shout, and let the exception reach the caller. A retry is safe because the shipment and
            //    refund steps are idempotent (see IShippingService and IPaymentGateway).
            order.Status = OrderStatus.Cancelled;

            try
            {
                await _orders.SaveAsync(order, ct);
            }
            catch (Exception ex)
            {
                _logger.LogCritical(
                    ex,
                    "Order {OrderId} was refunded (charge {ChargeId}) but could not be saved as cancelled. Retrying the cancellation will complete it.",
                    order.Id,
                    order.ChargeId);

                throw;
            }

            _logger.LogInformation("Order {OrderId} cancelled.", order.Id);

            // 5. Best-effort follow-ups. The order is already cancelled, so a failure here must not undo
            //    or hide that: log it and carry on.
            TryBestEffort(() => _inventory.Restock(order.Lines), "Restocking inventory", order.Id);

            TryBestEffort(() => _loyalty.Revoke(order.CustomerId, order.LoyaltyPoints), "Revoking loyalty points", order.Id);

            await TryBestEffortAsync(
                () => _notifier.NotifyAsync(
                    order.CustomerId,
                    $"Your order #{order.Id} has been cancelled. Reason: {reason}",
                    ct),
                "Sending the cancellation notification",
                order.Id,
                ct);

            return CancellationResult.Success();
        }

        private void TryBestEffort(Action action, string operation, int orderId)
        {
            try
            {
                action();
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "{Operation} failed for order {OrderId}.", operation, orderId);
            }
        }

        private async Task TryBestEffortAsync(Func<Task> action, string operation, int orderId, CancellationToken ct)
        {
            try
            {
                await action();
            }
            catch (OperationCanceledException) when (ct.IsCancellationRequested)
            {
                throw;   // cancellation is a request from the caller, not a failure to swallow
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "{Operation} failed for order {OrderId}.", operation, orderId);
            }
        }
    }
}
