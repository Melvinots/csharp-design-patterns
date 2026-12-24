using System.Collections.Concurrent;
using Flyweight.Icons;
using Flyweight.Models;

namespace Flyweight.Styles;

/// <summary>
/// The Flyweight Factory: the same status and speed always return the same <see cref="MarkerStyle"/> instance.
/// </summary>
public sealed class MarkerStyleFactory
{
    private readonly ConcurrentDictionary<(ParcelStatus Status, DeliverySpeed Speed), MarkerStyle> _styles = new();
    private readonly IIconLoader _iconLoader;

    public MarkerStyleFactory(IIconLoader iconLoader)
        => _iconLoader = iconLoader ?? throw new ArgumentNullException(nameof(iconLoader));

    /// <summary>How many different styles exist right now.</summary>
    public int StyleCount => _styles.Count;

    public MarkerStyle GetStyle(ParcelStatus status, DeliverySpeed speed)
    {
        // Undefined values such as (ParcelStatus)99 would also let the cache grow without a limit.
        if (!Enum.IsDefined(status))
            throw new ArgumentOutOfRangeException(nameof(status), status, "Unknown parcel status.");

        if (!Enum.IsDefined(speed))
            throw new ArgumentOutOfRangeException(nameof(speed), speed, "Unknown delivery speed.");

        // Two threads may both create a missing style, but only one is stored and both receive that one.
        return _styles.GetOrAdd((status, speed), key => CreateStyle(key.Status, key.Speed));
    }

    private MarkerStyle CreateStyle(ParcelStatus status, DeliverySpeed speed)
    {
        var icon = _iconLoader.Load(status, speed);

        if (icon is null || icon.Length == 0)
            throw new InvalidOperationException($"No icon was found for {status}, {speed}.");

        return new MarkerStyle(status, speed, GetColor(status), icon);
    }

    private static string GetColor(ParcelStatus status) => status switch
    {
        ParcelStatus.Pending => "Gray",
        ParcelStatus.InTransit => "Blue",
        ParcelStatus.OutForDelivery => "Orange",
        ParcelStatus.Delivered => "Green",
        ParcelStatus.Delayed => "Red",
        _ => throw new ArgumentOutOfRangeException(nameof(status), status, "This status has no color.")
    };
}
