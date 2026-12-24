using System.Globalization;
using Visitor.Items;

namespace Visitor.Visitors;

/// <summary>
/// A Concrete Visitor with another result type: the line on the customs form,
/// or null for items that do not cross a border in a parcel.
/// </summary>
public sealed class CustomsForm : ICartItemVisitor<string?>
{
    public string? Visit(PhysicalProduct product)
        => string.Create(CultureInfo.InvariantCulture, $"{product.Name}, {product.WeightKg:F2} kg, value {product.Price:F2}");

    public string? Visit(DigitalProduct product) => null;

    public string? Visit(GiftCard giftCard) => null;
}
