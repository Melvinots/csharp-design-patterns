using Visitor.Items;
using Visitor.Tests.Fakes;

namespace Visitor.Tests.Items;

public sealed class CartItemTests
{
    public static TheoryData<ICartItem, string> ItemsWithTheirMethod => new()
    {
        { new PhysicalProduct("Mug", 100m, 0.3m), "Physical" },
        { new DigitalProduct("E-book", 100m), "Digital" },
        { new GiftCard(100m), "GiftCard" }
    };

    // The items are only known as ICartItem here, and still the right method is called.
    [Theory]
    [MemberData(nameof(ItemsWithTheirMethod))]
    public void Accept_CallsTheMethodForThisKind_AndReturnsItsResult(ICartItem item, string expectedMethod)
    {
        var (method, visited) = item.Accept(new FakeVisitor());

        Assert.Equal(expectedMethod, method);
        Assert.Same(item, visited);
    }

    [Fact]
    public void Items_KeepTheirValues()
    {
        var mug = new PhysicalProduct("Mug", 100m, 0.3m);
        var book = new DigitalProduct("E-book", 50m);

        Assert.Equal(("Mug", 100m, 0.3m), (mug.Name, mug.Price, mug.WeightKg));
        Assert.Equal(("E-book", 50m), (book.Name, book.Price));
        Assert.Equal(("Gift card", 500m), (new GiftCard(500m).Name, new GiftCard(500m).Price));
    }

    [Fact]
    public void InvalidValues_AreRejected()
    {
        Assert.Throws<ArgumentException>("name", () => new PhysicalProduct(" ", 1m, 1m));
        Assert.Throws<ArgumentOutOfRangeException>("price", () => new PhysicalProduct("Mug", -1m, 1m));
        Assert.Throws<ArgumentOutOfRangeException>("weightKg", () => new PhysicalProduct("Mug", 1m, 0m));
        Assert.Throws<ArgumentException>("name", () => new DigitalProduct(" ", 1m));
        Assert.Throws<ArgumentOutOfRangeException>("price", () => new DigitalProduct("E-book", -1m));
        Assert.Throws<ArgumentOutOfRangeException>("price", () => new GiftCard(0m));
    }

    [Fact]
    public void FreeProducts_AreAllowed()
    {
        Assert.Equal(0m, new PhysicalProduct("Sample", 0m, 0.1m).Price);
        Assert.Equal(0m, new DigitalProduct("Free guide", 0m).Price);
    }
}
