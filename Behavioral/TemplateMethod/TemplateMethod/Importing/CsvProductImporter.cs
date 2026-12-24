using System.Globalization;
using TemplateMethod.Products;

namespace TemplateMethod.Importing;

/// <summary>
/// A Concrete Class: reads lines such as "TS-1,T-Shirt,499.00". It uses the default Clean step.
/// SIMPLIFIED: quoted values are not supported, so a name cannot contain a comma.
/// </summary>
public sealed class CsvProductImporter(ProductCatalog catalog) : ProductImporter(catalog)
{
    private const string Header = "sku,name,price";

    protected override IEnumerable<ProductRow> Parse(string content)
    {
        var lines = content.Split('\n', StringSplitOptions.RemoveEmptyEntries | StringSplitOptions.TrimEntries);

        if (!string.Equals(lines[0], Header, StringComparison.OrdinalIgnoreCase))
            throw new FormatException($"The first line must be '{Header}'.");

        return lines.Skip(1).Select(ParseLine);
    }

    private static ProductRow ParseLine(string line)
    {
        var values = line.Split(',', StringSplitOptions.TrimEntries);

        return new ProductRow(
            Sku: values[0],
            Name: values.ElementAtOrDefault(1) ?? "",
            Price: values.Length == 3 ? ParsePrice(values[2]) : null);
    }

    // Invariant culture: "499.00" must mean the same on a German server.
    private static decimal? ParsePrice(string text)
        => decimal.TryParse(
            text,
            NumberStyles.AllowDecimalPoint | NumberStyles.AllowLeadingSign,
            CultureInfo.InvariantCulture,
            out var price) ? price : null;
}
