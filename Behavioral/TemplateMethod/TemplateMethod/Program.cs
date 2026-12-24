using System.Globalization;
using Shared;
using TemplateMethod.Importing;
using TemplateMethod.Products;

DemoConsole.Title("Template Method Pattern: Importing Supplier Files");

var catalog = new ProductCatalog();

const string csvFile = """
    sku,name,price
    TS-1,T-Shirt,499.00
    CAP-1,Cap,cheap
    SO-1,Socks,99.50
    TS-1,T-Shirt again,450.00
    """;

const string jsonFile = """
    [
      { "sku": "mug-1", "name": "Mug", "priceInCents": 25000 },
      { "sku": "bag-1", "name": "", "priceInCents": 80000 }
    ]
    """;

RunImport("CSV supplier", new CsvProductImporter(catalog), csvFile);
RunImport("JSON supplier", new JsonProductImporter(catalog), jsonFile);

DemoConsole.Section("The catalog after both imports");

DemoConsole.Table(
    ["SKU", "Name", "Price"],
    catalog.Products.Select(product => new[]
    {
        product.Sku,
        product.Name,
        product.Price.ToString("F2", CultureInfo.InvariantCulture)
    }));

DemoConsole.WaitForExit();

// Works for every importer: the steps are the same, whatever the file looks like.
static void RunImport(string supplier, ProductImporter importer, string content)
{
    DemoConsole.Section(supplier);

    var result = importer.Import(content);

    DemoConsole.Success($"{result.SavedCount} saved");

    foreach (var row in result.Rejected)
    {
        DemoConsole.Failure($"Product {row.Number}: {row.Reason}");
    }

    Console.WriteLine();
}
