using Prototype.Listings;

namespace Prototype.Tests.Listings;

public sealed class ListingRulesTests
{
    [Theory]
    [InlineData(null)]
    [InlineData("")]
    [InlineData(" ")]
    public void BlankText_IsRejected(string? text)
    {
        var shirt = TestData.Shirt();
        var ebook = TestData.Ebook();

        Assert.ThrowsAny<ArgumentException>(() => new DigitalListing(text!, "Title", 1m));
        Assert.ThrowsAny<ArgumentException>(() => new DigitalListing("SKU", text!, 1m));
        Assert.ThrowsAny<ArgumentException>(() => shirt.Rename(text!));
        Assert.ThrowsAny<ArgumentException>(() => shirt.AddTag(text!));
        Assert.ThrowsAny<ArgumentException>(() => ebook.AddFileFormat(text!));

        Assert.Equal("Blue T-Shirt", shirt.Title);
        Assert.Equal(["first", "second"], shirt.Tags);
        Assert.Equal(["PDF"], ebook.FileFormats);
    }

    [Fact]
    public void NullPhoto_IsRejected()
    {
        Assert.Throws<ArgumentNullException>(() => TestData.Shirt().AddPhoto(null!));
    }

    [Fact]
    public void NegativePrice_IsRejected_ButFreeIsAllowed()
    {
        var shirt = TestData.Shirt();

        Assert.Throws<ArgumentOutOfRangeException>(() => new DigitalListing("SKU", "Title", -0.01m));
        Assert.Throws<ArgumentOutOfRangeException>(() => shirt.ChangePrice(-0.01m));

        shirt.ChangePrice(0m);
        Assert.Equal(0m, shirt.Price);
    }

    [Theory]
    [InlineData(0)]
    [InlineData(-1)]
    public void WeightAndStockQuantity_MustBePositive(int value)
    {
        Assert.Throws<ArgumentOutOfRangeException>(() => new PhysicalListing("SKU", "Title", 1m, weightKg: value));
        Assert.Throws<ArgumentOutOfRangeException>(() => TestData.Shirt().AddStock(value));
    }

    [Fact]
    public void AddStock_AddsToTheCurrentStock()
    {
        var shirt = TestData.Shirt();

        shirt.AddStock(5);

        Assert.Equal(30, shirt.Stock);
    }
}
