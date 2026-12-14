using Facade.Enums;

namespace Facade.Models
{
    /// <summary>The outcome of a cancellation, in domain terms. HTTP status codes are the controller's concern.</summary>
    public sealed record CancellationResult(CancellationStatus Status)
    {
        public static CancellationResult Success() => new(CancellationStatus.Success);

        public static CancellationResult NotFound() => new(CancellationStatus.NotFound);

        public static CancellationResult AlreadyCancelled() => new(CancellationStatus.AlreadyCancelled);

        public static CancellationResult NotCancellable() => new(CancellationStatus.NotCancellable);

        public static CancellationResult ShipmentCannotBeCancelled() => new(CancellationStatus.ShipmentCannotBeCancelled);
    }
}
