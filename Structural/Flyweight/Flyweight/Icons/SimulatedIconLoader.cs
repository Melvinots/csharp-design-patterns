using Flyweight.Models;

namespace Flyweight.Icons;

public sealed class SimulatedIconLoader : IIconLoader
{
    // A 32 x 32 icon with 4 bytes per pixel (red, green, blue, alpha).
    private const int IconSizeInBytes = 32 * 32 * 4;

    // SIMULATED: No file is read. The bytes only stand in for a real bitmap.
    public byte[] Load(ParcelStatus status, DeliverySpeed speed) => new byte[IconSizeInBytes];
}
