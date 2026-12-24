using System.Globalization;
using Flyweight.Models;

namespace Flyweight.Styles;

/// <summary>
/// The Flyweight: holds only the state that many markers have in common (intrinsic state).
/// It is shared, so it must never change after it is created.
/// </summary>
public sealed class MarkerStyle
{
    public ParcelStatus Status { get; }
    public DeliverySpeed Speed { get; }
    public string Color { get; }
    public ReadOnlyMemory<byte> Icon { get; }

    // Internal: code outside this project has to ask MarkerStyleFactory, which is what guarantees sharing.
    internal MarkerStyle(ParcelStatus status, DeliverySpeed speed, string color, byte[] icon)
    {
        Status = status;
        Speed = speed;
        Color = color;
        Icon = icon.ToArray(); // our own copy, so nobody else holds an array that could change a shared style
    }

    /// <summary>
    /// Draws one marker. What differs per marker (extrinsic state) is passed in and never stored.
    /// </summary>
    public string Draw(string parcelId, double latitude, double longitude)
        => string.Create(
            CultureInfo.InvariantCulture,
            $"[{Color}, {Speed}] {parcelId} at ({latitude:F4}, {longitude:F4})");
}
