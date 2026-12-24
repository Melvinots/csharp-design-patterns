using Prototype.Listings;
using Prototype.Models;

namespace Prototype.Tests;

/// <summary>Fully filled listings, so a value that is missing from a copy is noticed.</summary>
public static class TestData
{
    public static PhysicalListing Shirt()
    {
        var shirt = new PhysicalListing("TS-BLUE", "Blue T-Shirt", 499m, weightKg: 0.2m);
        Fill(shirt);
        shirt.AddStock(25);

        return shirt;
    }

    public static DigitalListing Ebook()
    {
        var ebook = new DigitalListing("EB-001", "Learn C#", 199m);
        Fill(ebook);
        ebook.AddFileFormat("PDF");

        return ebook;
    }

    /// <summary>Every kind of listing. The shared copy rules run against each of them.</summary>
    public static TheoryData<Listing> AllListings() => new() { Shirt(), Ebook() };

    private static void Fill(Listing listing)
    {
        listing.AddTag("first");
        listing.AddTag("second");
        listing.AddPhoto(new Photo("https://example.com/1.png", "Front"));
        listing.Publish();
    }
}
