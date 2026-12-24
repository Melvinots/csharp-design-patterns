using System.Collections.Concurrent;
using Flyweight.Icons;
using Flyweight.Models;

namespace Flyweight.Tests.Fakes;

/// <summary>Records every load, so tests can prove that an icon is not loaded again.</summary>
public sealed class FakeIconLoader : IIconLoader
{
    private readonly ConcurrentQueue<(ParcelStatus Status, DeliverySpeed Speed)> _loads = new();

    public IReadOnlyCollection<(ParcelStatus Status, DeliverySpeed Speed)> Loads => _loads;

    /// <summary>What Load returns. Null simulates a loader that breaks its contract.</summary>
    public byte[]? Icon { get; set; } = [1, 2, 3];

    public byte[] Load(ParcelStatus status, DeliverySpeed speed)
    {
        _loads.Enqueue((status, speed));
        return Icon!;
    }
}
