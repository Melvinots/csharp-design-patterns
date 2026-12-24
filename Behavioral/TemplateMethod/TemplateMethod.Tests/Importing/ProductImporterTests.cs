using TemplateMethod.Importing;
using TemplateMethod.Products;
using TemplateMethod.Tests.Fakes;

namespace TemplateMethod.Tests.Importing;

/// <summary>The steps every import shares, tested without any file format.</summary>
public sealed class ProductImporterTests
{
    private readonly ProductCatalog _catalog = new();

    [Fact]
    public void Import_SavesGoodRows_AndReportsBadOnes()
    {
        var importer = new FakeImporter(
            _catalog,
            new ProductRow("A", "First", 10m),
            new ProductRow("", "No SKU", 10m),
            new ProductRow("B", "Second", 0m));

        var result = importer.Import("content");

        Assert.Equal(2, result.SavedCount);
        Assert.Equal(2, Assert.Single(result.Rejected).Number);
        Assert.Equal([new Product("A", "First", 10m), new Product("B", "Second", 0m)], _catalog.Products);
    }

    public static TheoryData<ProductRow, string> BadRows => new()
    {
        { new ProductRow(" ", "Name", 1m), "SKU is missing" },
        { new ProductRow("A", " ", 1m), "name is missing" },
        { new ProductRow("A", "Name", null), "missing or unreadable" },
        { new ProductRow("A", "Name", -0.01m), "negative" }
    };

    [Theory]
    [MemberData(nameof(BadRows))]
    public void BadRow_IsRejectedWithAReason(ProductRow row, string expectedReason)
    {
        var result = new FakeImporter(_catalog, row).Import("content");

        Assert.Contains(expectedReason, Assert.Single(result.Rejected).Reason);
        Assert.Equal(0, result.SavedCount);
        Assert.Empty(_catalog.Products);
    }

    [Fact]
    public void SameSkuTwice_KeepsTheFirst()
    {
        var importer = new FakeImporter(_catalog, new ProductRow("A", "First", 1m), new ProductRow("A", "Second", 2m));

        var result = importer.Import("content");

        Assert.Equal("First", Assert.Single(_catalog.Products).Name);
        Assert.Equal(new RejectedRow(2, "The SKU A is in the file more than once."), Assert.Single(result.Rejected));
    }

    [Fact]
    public void Clean_RunsBeforeTheChecks()
    {
        // The SKUs are blank and different. Only after cleaning are they valid, and duplicates.
        var importer = new SameSkuImporter(_catalog, new ProductRow("", "First", 1m), new ProductRow(" ", "Second", 2m));

        var result = importer.Import("content");

        Assert.Equal(new Product("SAME", "First", 1m), Assert.Single(_catalog.Products));
        Assert.Contains("more than once", Assert.Single(result.Rejected).Reason);
    }

    [Fact]
    public void BrokenFile_SavesNothing()
    {
        var importer = new FakeImporter(_catalog, new ProductRow("A", "First", 1m)) { BreaksAtTheEnd = true };

        Assert.Throws<FormatException>(() => importer.Import("content"));

        Assert.Empty(_catalog.Products);
    }

    [Fact]
    public void SecondImport_UpdatesExistingProducts()
    {
        new FakeImporter(_catalog, new ProductRow("A", "Old", 1m)).Import("content");
        new FakeImporter(_catalog, new ProductRow("A", "New", 2m)).Import("content");

        Assert.Equal(new Product("A", "New", 2m), Assert.Single(_catalog.Products));
    }

    [Theory]
    [InlineData(null)]
    [InlineData(" ")]
    public void EmptyContent_IsRejected(string? content)
    {
        Assert.ThrowsAny<ArgumentException>(() => new FakeImporter(_catalog).Import(content!));
    }

    [Fact]
    public void NullCatalog_IsRejected()
    {
        Assert.Throws<ArgumentNullException>(() => new FakeImporter(null!));
    }
}
