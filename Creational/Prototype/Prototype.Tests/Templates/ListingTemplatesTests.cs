using Prototype.Listings;
using Prototype.Templates;

namespace Prototype.Tests.Templates;

public sealed class ListingTemplatesTests
{
    private readonly ListingTemplates _templates = new();

    [Fact]
    public void Create_ReturnsTheRightKindOfListing()
    {
        _templates.Register("shirt", TestData.Shirt());
        _templates.Register("e-book", TestData.Ebook());

        var shirt = Assert.IsType<PhysicalListing>(_templates.Create("shirt", "TS-RED"));
        var ebook = Assert.IsType<DigitalListing>(_templates.Create("e-book", "EB-002"));

        Assert.Equal("TS-RED", shirt.Sku);
        Assert.Equal("Blue T-Shirt", shirt.Title);
        Assert.Equal("EB-002", ebook.Sku);
        Assert.Equal(["PDF"], ebook.FileFormats);
    }

    [Fact]
    public void ChangingACreatedListing_DoesNotChangeTheTemplate()
    {
        _templates.Register("shirt", TestData.Shirt());

        _templates.Create("shirt", "TS-1").AddTag("changed");

        Assert.Equal(["first", "second"], _templates.Create("shirt", "TS-2").Tags);
    }

    [Fact]
    public void ChangingTheRegisteredListing_DoesNotChangeTheTemplate()
    {
        var shirt = TestData.Shirt();
        _templates.Register("shirt", shirt);

        shirt.AddTag("changed");

        Assert.Equal(["first", "second"], _templates.Create("shirt", "TS-1").Tags);
    }

    [Fact]
    public void Register_DuplicateName_Throws_AndKeepsTheFirst()
    {
        _templates.Register("product", TestData.Shirt());

        Assert.Throws<InvalidOperationException>(() => _templates.Register("product", TestData.Ebook()));

        Assert.IsType<PhysicalListing>(_templates.Create("product", "SKU"));
    }

    [Fact]
    public void Create_UnknownName_Throws()
    {
        Assert.Throws<KeyNotFoundException>(() => _templates.Create("unknown", "SKU"));
    }

    [Theory]
    [InlineData(null)]
    [InlineData(" ")]
    public void BlankName_IsRejected(string? name)
    {
        Assert.ThrowsAny<ArgumentException>(() => _templates.Register(name!, TestData.Shirt()));
        Assert.ThrowsAny<ArgumentException>(() => _templates.Create(name!, "SKU"));
    }

    [Fact]
    public void Register_RejectsNullListing()
    {
        Assert.Throws<ArgumentNullException>(() => _templates.Register("shirt", null!));
    }
}
