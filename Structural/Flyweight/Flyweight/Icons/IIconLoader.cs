using Flyweight.Models;

namespace Flyweight.Icons;

/// <summary>Loads the icon bitmap for one kind of marker. This is the expensive part of a style.</summary>
public interface IIconLoader
{
    byte[] Load(ParcelStatus status, DeliverySpeed speed);
}
