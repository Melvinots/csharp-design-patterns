using Facade.Enums;
using Facade.Interfaces;
using Facade.Models;
using Microsoft.AspNetCore.Mvc;

namespace Facade.Controllers
{
    /// <summary>
    /// Translates between HTTP and the facade. This is the only place that knows about status codes.
    /// A real API must also authenticate the caller and check that the order belongs to them (or that
    /// they are staff) before calling the facade.
    /// </summary>
    [ApiController]
    [Route("api/orders")]
    public class OrdersController(ICancellationService cancellation) : ControllerBase
    {
        [HttpPost("{orderId:int}/cancel")]
        public async Task<IActionResult> CancelOrder(
            int orderId,
            [FromBody] CancelOrderRequest request,
            CancellationToken ct)
        {
            var result = await cancellation.CancelOrderAsync(orderId, request.Reason, ct);

            return result.Status switch
            {
                CancellationStatus.Success => Ok("Order successfully cancelled."),
                CancellationStatus.NotFound => NotFound("Order not found."),
                CancellationStatus.AlreadyCancelled => Conflict("Order has already been cancelled."),
                CancellationStatus.NotCancellable => Conflict("Order cannot be cancelled because it has already shipped or been delivered."),
                CancellationStatus.ShipmentCannotBeCancelled => Conflict("The shipment can no longer be cancelled, so the order was left unchanged."),

                // A new status must be mapped on purpose; a silent 500 would hide the gap.
                _ => throw new ArgumentOutOfRangeException(nameof(result), result.Status, "Unmapped cancellation status.")
            };
        }
    }
}
