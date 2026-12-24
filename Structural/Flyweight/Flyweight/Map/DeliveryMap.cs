using Flyweight.Models;
using Flyweight.Styles;

namespace Flyweight.Map;

/// <summary>The Client: keeps the markers and gets every style from the factory.</summary>
public sealed class DeliveryMap
{
    private readonly Dictionary<string, ParcelMarker> _markers = [];
    private readonly MarkerStyleFactory _styleFactory;

    public DeliveryMap(MarkerStyleFactory styleFactory)
        => _styleFactory = styleFactory ?? throw new ArgumentNullException(nameof(styleFactory));

    public IReadOnlyCollection<ParcelMarker> Markers => _markers.Values;

    public ParcelMarker AddParcel(
        string parcelId, double latitude, double longitude, ParcelStatus status, DeliverySpeed speed)
    {
        var marker = new ParcelMarker(parcelId, latitude, longitude, _styleFactory.GetStyle(status, speed));

        if (!_markers.TryAdd(parcelId, marker))
            throw new InvalidOperationException($"Parcel '{parcelId}' is already on the map.");

        return marker;
    }

    public void UpdateStatus(string parcelId, ParcelStatus status)
    {
        ArgumentException.ThrowIfNullOrWhiteSpace(parcelId);

        if (!_markers.TryGetValue(parcelId, out var marker))
            throw new KeyNotFoundException($"Parcel '{parcelId}' is not on the map.");

        marker.ChangeStyle(_styleFactory.GetStyle(status, marker.Style.Speed));
    }
}
