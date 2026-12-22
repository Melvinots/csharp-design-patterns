namespace Bridge.Delivery;

/// <summary>What a simulated channel would have put on the wire.</summary>
public sealed record ChannelDelivery(string Recipient, string? Title, string Body);
