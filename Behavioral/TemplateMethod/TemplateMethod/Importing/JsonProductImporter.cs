using System.Text.Json;
using TemplateMethod.Products;

namespace TemplateMethod.Importing;

/// <summary>
/// A Concrete Class: this supplier sends JSON with prices in cents and SKUs in lower case.
/// </summary>
public sealed class JsonProductImporter(ProductCatalog catalog) : ProductImporter(catalog)
{
    private static readonly JsonSerializerOptions Options = new(JsonSerializerDefaults.Web);

    protected override IEnumerable<ProductRow> Parse(string content)
    {
        try
        {
            var items = JsonSerializer.Deserialize<JsonItem?[]>(content, Options)
                ?? throw new FormatException("The file does not contain a list of products.");

            return items.Select(item => new ProductRow(
                Sku: item?.Sku ?? "",
                Name: item?.Name ?? "",
                Price: item?.PriceInCents / 100m));
        }
        catch (JsonException ex)
        {
            throw new FormatException("The file is not valid JSON.", ex);
        }
    }

    // The shop writes SKUs in upper case. Without this, "ts-1" and "TS-1" would be two products.
    protected override ProductRow Clean(ProductRow row) => row with { Sku = row.Sku.ToUpperInvariant() };

    private sealed record JsonItem(string? Sku, string? Name, long? PriceInCents);
}
