using TemplateMethod.Importing;
using TemplateMethod.Products;

namespace TemplateMethod.Tests.Fakes;

/// <summary>Returns fixed rows instead of reading a file, so the shared steps can be tested without a file format.</summary>
public sealed class FakeImporter(ProductCatalog catalog, params ProductRow[] rows) : ProductImporter(catalog)
{
    /// <summary>Simulates a file that turns out to be broken after the last row.</summary>
    public bool BreaksAtTheEnd { get; init; }

    protected override IEnumerable<ProductRow> Parse(string content)
    {
        foreach (var row in rows)
            yield return row;

        if (BreaksAtTheEnd)
            throw new FormatException("Broken file.");
    }
}

/// <summary>Uses the optional step to turn every SKU into the same one.</summary>
public sealed class SameSkuImporter(ProductCatalog catalog, params ProductRow[] rows) : ProductImporter(catalog)
{
    protected override IEnumerable<ProductRow> Parse(string content) => rows;

    protected override ProductRow Clean(ProductRow row) => row with { Sku = "SAME" };
}
