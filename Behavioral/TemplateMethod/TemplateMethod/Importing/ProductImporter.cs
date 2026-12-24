using TemplateMethod.Products;

namespace TemplateMethod.Importing;

/// <summary>
/// The Abstract Class: fixes the steps of every import and their order.
/// Subclasses fill in the steps that differ per supplier.
/// </summary>
public abstract class ProductImporter
{
    private readonly ProductCatalog _catalog;

    protected ProductImporter(ProductCatalog catalog)
        => _catalog = catalog ?? throw new ArgumentNullException(nameof(catalog));

    /// <summary>
    /// The Template Method. It is not virtual, so no subclass can skip a check or change the order.
    /// </summary>
    /// <exception cref="FormatException">The file as a whole cannot be read. Nothing is saved.</exception>
    public ImportResult Import(string content)
    {
        ArgumentException.ThrowIfNullOrWhiteSpace(content);

        var accepted = new Dictionary<string, Product>(StringComparer.Ordinal);
        var rejected = new List<RejectedRow>();
        var number = 0;

        foreach (var parsedRow in Parse(content))
        {
            number++;
            var row = Clean(parsedRow);

            if (FindProblem(row, accepted) is { } problem)
                rejected.Add(new RejectedRow(number, problem));
            else
                accepted.Add(row.Sku, new Product(row.Sku, row.Name, row.Price!.Value));
        }

        // Saved at the very end, so a file that turns out to be broken half way saves nothing.
        foreach (var product in accepted.Values)
        {
            _catalog.Save(product);
        }

        return new ImportResult(accepted.Count, rejected);
    }

    /// <summary>A required step: every subclass must say how its file is read.</summary>
    /// <exception cref="FormatException">The file as a whole cannot be read.</exception>
    protected abstract IEnumerable<ProductRow> Parse(string content);

    /// <summary>An optional step (a "hook"): subclasses may correct a row before it is checked. Does nothing by default.</summary>
    protected virtual ProductRow Clean(ProductRow row) => row;

    // A fixed step: private, so the rules are the same for every supplier.
    private static string? FindProblem(ProductRow row, Dictionary<string, Product> accepted)
    {
        if (string.IsNullOrWhiteSpace(row.Sku))
            return "The SKU is missing.";

        if (string.IsNullOrWhiteSpace(row.Name))
            return "The name is missing.";

        if (row.Price is null)
            return "The price is missing or unreadable.";

        if (row.Price < 0)
            return "The price is negative.";

        if (accepted.ContainsKey(row.Sku))
            return $"The SKU {row.Sku} is in the file more than once.";

        return null;
    }
}
