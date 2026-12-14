using System.ComponentModel.DataAnnotations;

namespace Facade.Models
{
    public sealed record CancelOrderRequest(
        [property: Required, StringLength(500)] string Reason);
}
