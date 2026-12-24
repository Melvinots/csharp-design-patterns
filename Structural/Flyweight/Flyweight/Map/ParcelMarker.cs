using Flyweight.Styles;

namespace Flyweight.Map;

/// <summary>
/// The Context: one pin on the map. It owns what is unique to it (extrinsic state)
/// and only points to the style it shares with other markers.
/// </summary>
public sealed class ParcelMarker
{
    public string ParcelId { get; }
    public double Latitude { get; }
    public double Longitude { get; }
    public MarkerStyle Style { get; private set; }

    public ParcelMarker(string parcelId, double latitude, double longitude, MarkerStyle style)
    {
        ArgumentException.ThrowIfNullOrWhiteSpace(parcelId);
        ArgumentNullException.ThrowIfNull(style);

        // "is not (>= and <=)" also rejects NaN, which "< -90 or > 90" would let through.
        if (latitude is not (>= -90 and <= 90))
            throw new ArgumentOutOfRangeException(nameof(latitude), latitude, "Latitude must be between -90 and 90.");

        if (longitude is not (>= -180 and <= 180))
            throw new ArgumentOutOfRangeException(nameof(longitude), longitude, "Longitude must be between -180 and 180.");

        ParcelId = parcelId;
        Latitude = latitude;
        Longitude = longitude;
        Style = style;
    }

    /// <summary>Points this marker to another shared style. The old style is left untouched for its other users.</summary>
    public void ChangeStyle(MarkerStyle style)
        => Style = style ?? throw new ArgumentNullException(nameof(style));

    public string Draw() => Style.Draw(ParcelId, Latitude, Longitude);
}
