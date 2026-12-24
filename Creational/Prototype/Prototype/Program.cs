using System.Globalization;
using Prototype.Listings;
using Prototype.Models;
using Prototype.Templates;
using Shared;

DemoConsole.Title("Prototype Pattern: Duplicate a Product Listing");

DemoConsole.Section("Duplicate a listing, then edit the copy");

var blueShirt = new PhysicalListing("TS-BLUE", "Blue T-Shirt", 499m, weightKg: 0.2m);
blueShirt.AddTag("cotton");
blueShirt.AddPhoto(new Photo("https://example.com/size-chart.png", "Size chart"));
blueShirt.AddStock(25);
blueShirt.Publish();

var redShirt = blueShirt.Clone("TS-RED");
redShirt.Rename("Red T-Shirt");
redShirt.AddTag("new");

ShowListings(blueShirt, redShirt);

DemoConsole.Info("Blue stock", blueShirt.Stock);
DemoConsole.Info("Red stock", redShirt.Stock);
DemoConsole.Info("Same tag list?", ReferenceEquals(blueShirt.Tags, redShirt.Tags));
DemoConsole.Info("Same photo?", ReferenceEquals(blueShirt.Photos[0], redShirt.Photos[0]));
DemoConsole.Note("The list must be separate. The photo cannot change, so sharing it is safe.");
Console.WriteLine();

DemoConsole.Section("Create listings from templates");

var ebook = new DigitalListing("TEMPLATE-EBOOK", "Untitled e-book", 199m);
ebook.AddTag("e-book");
ebook.AddFileFormat("PDF");
ebook.AddFileFormat("EPUB");

var templates = new ListingTemplates();
templates.Register("shirt", blueShirt);
templates.Register("e-book", ebook);

// Create returns a Listing. This code does not need to know which class it got.
ShowListings(
    templates.Create("shirt", "TS-GREEN"),
    templates.Create("e-book", "EB-001"));

DemoConsole.WaitForExit();

static void ShowListings(params Listing[] listings) =>
    DemoConsole.Table(
        ["SKU", "Class", "Title", "Price", "Tags", "Status"],
        listings.Select(listing => new[]
        {
            listing.Sku,
            listing.GetType().Name,
            listing.Title,
            listing.Price.ToString("F2", CultureInfo.InvariantCulture),
            string.Join(", ", listing.Tags),
            listing.IsPublished ? "Published" : "Draft"
        }));
