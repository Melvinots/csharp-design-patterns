using AbstractFactory.Models;

namespace AbstractFactory.Tests.Models;

public sealed class CartItemTests
{
    [Fact]
    public void CartItem_KeepsNameAndPrice_AndMayBeFree()
    {
        var item = new CartItem("Mouse", 189.99m);

        Assert.Equal("Mouse", item.Name);
        Assert.Equal(189.99m, item.Price);
        Assert.Equal(0m, new CartItem("Sticker", 0m).Price);
    }

    [Theory]
    [InlineData(null)]
    [InlineData("")]
    [InlineData(" ")]
    public void CartItem_RejectsBlankName(string? name)
    {
        Assert.ThrowsAny<ArgumentException>(() => new CartItem(name!, 1m));
    }

    [Fact]
    public void CartItem_RejectsNegativePrice()
    {
        Assert.Throws<ArgumentOutOfRangeException>(() => new CartItem("Mouse", -0.01m));
    }

    [Fact]
    public void CartItem_RejectsFractionsOfACent()
    {
        Assert.Throws<ArgumentException>("price", () => new CartItem("Mouse", 1.005m));
    }
}
