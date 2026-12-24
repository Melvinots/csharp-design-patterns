using Prototype.Listings;
using Prototype.Models;

namespace Prototype.Tests.Listings;

public sealed class ListingCloneTests
{
    // ---------- What is copied (every kind of listing)

    [Theory]
    [MemberData(nameof(TestData.AllListings), MemberType = typeof(TestData))]
    public void Clone_HasTheSameClassAndContent(Listing original)
    {
        var copy = original.Clone("NEW-SKU");

        Assert.NotSame(original, copy);
        Assert.Equal(original.GetType(), copy.GetType());
        Assert.Equal(original.Title, copy.Title);
        Assert.Equal(original.Price, copy.Price);
        Assert.Equal(["first", "second"], copy.Tags);
        Assert.Equal(original.Photos, copy.Photos);
    }

    [Fact]
    public void Clone_CopiesWhatOnlyOneKindOfListingHas()
    {
        Assert.Equal(0.2m, TestData.Shirt().Clone("NEW-SKU").WeightKg);
        Assert.Equal(["PDF"], TestData.Ebook().Clone("NEW-SKU").FileFormats);
    }

    // ---------- What is not copied

    [Theory]
    [MemberData(nameof(TestData.AllListings), MemberType = typeof(TestData))]
    public void Clone_GetsItsOwnSku_AndStartsAsADraft(Listing original)
    {
        var originalSku = original.Sku;

        var copy = original.Clone("NEW-SKU");

        Assert.Equal("NEW-SKU", copy.Sku);
        Assert.False(copy.IsPublished);
        Assert.Equal(originalSku, original.Sku);
        Assert.True(original.IsPublished);
    }

    [Fact]
    public void Clone_HasNoStock()
    {
        var original = TestData.Shirt();

        Assert.Equal(0, original.Clone("NEW-SKU").Stock);
        Assert.Equal(25, original.Stock);
    }

    // ---------- Independence, in both directions

    [Theory]
    [MemberData(nameof(TestData.AllListings), MemberType = typeof(TestData))]
    public void ChangingTheCopy_DoesNotChangeTheOriginal(Listing original)
    {
        var (title, price) = (original.Title, original.Price);

        ChangeEverything(original.Clone("NEW-SKU"));

        AssertUnchanged(original, title, price);
    }

    [Theory]
    [MemberData(nameof(TestData.AllListings), MemberType = typeof(TestData))]
    public void ChangingTheOriginal_DoesNotChangeTheCopy(Listing original)
    {
        var copy = original.Clone("NEW-SKU");
        var (title, price) = (copy.Title, copy.Price);

        ChangeEverything(original);

        AssertUnchanged(copy, title, price);
    }

    [Fact]
    public void FileFormats_AreIndependent()
    {
        var original = TestData.Ebook();
        var copy = original.Clone("NEW-SKU");

        copy.AddFileFormat("EPUB");

        Assert.Equal(["PDF"], original.FileFormats);
        Assert.Equal(["PDF", "EPUB"], copy.FileFormats);
    }

    [Fact]
    public void CopyOfACopy_IsIndependentToo()
    {
        var first = TestData.Shirt().Clone("COPY-1");
        first.AddTag("third");

        var second = first.Clone("COPY-2");
        second.AddTag("fourth");

        Assert.Equal(["first", "second", "third"], first.Tags);
        Assert.Equal(["first", "second", "third", "fourth"], second.Tags);
    }

    // ---------- Input rules

    [Theory]
    [InlineData(null)]
    [InlineData("")]
    [InlineData(" ")]
    public void Clone_RejectsBlankSku(string? sku)
    {
        Assert.ThrowsAny<ArgumentException>(() => TestData.Shirt().Clone(sku!));
        Assert.ThrowsAny<ArgumentException>(() => TestData.Ebook().Clone(sku!));
    }

    private static void ChangeEverything(Listing listing)
    {
        listing.Rename("Changed");
        listing.ChangePrice(1m);
        listing.AddTag("changed");
        listing.AddPhoto(new Photo("https://example.com/changed.png", "Changed"));
    }

    private static void AssertUnchanged(Listing listing, string title, decimal price)
    {
        Assert.Equal(title, listing.Title);
        Assert.Equal(price, listing.Price);
        Assert.Equal(["first", "second"], listing.Tags);
        Assert.Single(listing.Photos);
    }
}
