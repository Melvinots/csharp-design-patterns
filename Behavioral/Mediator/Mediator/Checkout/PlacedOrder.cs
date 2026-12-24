namespace Mediator.Checkout;

public sealed record PlacedOrder(string Country, string Shipping, decimal Total);
