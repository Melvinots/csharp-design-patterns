using TemplateMethod.Importing;
using TemplateMethod.Products;

namespace TemplateMethod.Tests.Importing;

public sealed class JsonProductImporterTests
{
    private readonly ProductCatalog _catalog = new();
    private readonly JsonProductImporter _importer;

    public JsonProductImporterTests() => _importer = new JsonProductImporter(_catalog);

    [Fact]
    public void ReadsProducts_WithPricesInCents_AndUpperCaseSkus()
    {
        var result = _importer.Import("""[{ "sku": "mug-1", "name": "Mug", "priceInCents": 24999 }]""");

        Assert.Empty(result.Rejected);
        Assert.Equal(new Product("MUG-1", "Mug", 249.99m), Assert.Single(_catalog.Products));
    }

    [Fact]
    public void SkusThatDifferOnlyInCase_AreDuplicates()
    {
        var result = _importer.Import("""
            [
              { "sku": "mug-1", "name": "Mug", "priceInCents": 100 },
              { "sku": "MUG-1", "name": "Mug", "priceInCents": 200 }
            ]
            """);

        Assert.Equal(1, result.SavedCount);
        Assert.Equal(2, Assert.Single(result.Rejected).Number);
    }

    [Theory]
    [InlineData("""{ "name": "Mug", "priceInCents": 100 }""")]
    [InlineData("""{ "sku": "mug-1", "priceInCents": 100 }""")]
    [InlineData("""{ "sku": "mug-1", "name": "Mug" }""")]
    [InlineData("null")]
    public void MissingValues_AreRejected(string item)
    {
        var result = _importer.Import($"[{item}]");

        Assert.Single(result.Rejected);
        Assert.Empty(_catalog.Products);
    }

    [Theory]
    [InlineData("not json")]
    [InlineData("null")]
    public void UnreadableFile_ThrowsFormatException(string content)
    {
        Assert.Throws<FormatException>(() => _importer.Import(content));
    }
}
