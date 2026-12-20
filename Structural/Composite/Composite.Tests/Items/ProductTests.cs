using Composite.Items;

namespace Composite.Tests.Items;

public sealed class ProductTests
{
    [Fact]
    public void Product_ReturnsItsOwnPriceAndWeight()
    {
        var product = new Product("Keyboard", 1500m, 0.8m);

        Assert.Equal(1500m, product.GetPrice());
        Assert.Equal(0.8m, product.GetWeightKg());
    }

    [Fact]
    public void Product_FreeAndWeightless_IsAllowed()
    {
        var product = new Product("Sticker", 0m, 0m);

        Assert.Equal(0m, product.GetPrice());
        Assert.Equal(0m, product.GetWeightKg());
    }

    [Theory]
    [InlineData("")]
    [InlineData("   ")]
    public void Product_EmptyName_Throws(string name)
    {
        Assert.Throws<ArgumentException>(() => new Product(name, 100m, 1m));
    }

    [Theory]
    [InlineData(-1)]
    [InlineData(-100)]
    public void Product_NegativePrice_Throws(decimal price)
    {
        Assert.Throws<ArgumentOutOfRangeException>(() => new Product("Keyboard", price, 1m));
    }

    [Fact]
    public void Product_NegativeWeight_Throws()
    {
        Assert.Throws<ArgumentOutOfRangeException>(() => new Product("Keyboard", 100m, -0.1m));
    }

    [Fact]
    public void Product_ToInvoiceLines_IsOneLineAtDepthZero()
    {
        var product = new Product("Keyboard", 1500m, 0.8m);

        var line = Assert.Single(product.ToInvoiceLines());

        Assert.Equal(0, line.Depth);
        Assert.Equal("Keyboard", line.Name);
        Assert.Equal(1500m, line.Amount);
    }
}
