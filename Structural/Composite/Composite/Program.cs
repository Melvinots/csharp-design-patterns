using Composite.Interfaces;
using Composite.Items;
using Shared;

DemoConsole.Title("Composite Pattern: Cart Bundles Demo");

var scenarios = new (string Description, ICartItem Item)[]
{
    ("A single product",
        new Product("Pencil", 6m, 0.05m)),

    ("A simple bundle (10% off)",
        Kit("Office Kit", 10m,
            new Product("Notebook", 100m, 0.5m),
            new Product("Pen", 50m, 0.1m))),

    ("A kit of kits with nested discounts (10% inside 18%)",
        Kit("Back-to-School Kit", 18m,
            Kit("Stationery Kit", 10m,
                new Product("Pencil", 6m, 0.05m),
                new Product("Notebook", 4m, 0.5m)))),

    ("A subscription inside a kit (it has no weight)",
        Kit("Developer Starter Kit", 5m,
            new Product("Keyboard", 1500m, 0.8m),
            new Product("Mouse", 500m, 0.2m),
            new Subscription("Cloud Service (monthly)", 300m)))
};

foreach (var (description, item) in scenarios)
{
    DemoConsole.Section(description);

    // The same calls work for one product or a kit of kits. That is the pattern.
    DemoConsole.Info("Name", item.Name);
    DemoConsole.Info("Price", item.GetPrice().ToString("F2"));
    DemoConsole.Info("Weight", $"{item.GetWeightKg():F2} kg");

    DemoConsole.Table(
        ["Invoice line", "Amount"],
        item.ToInvoiceLines().Select(line => new[]
        {
            new string(' ', line.Depth * 2) + line.Name,
            line.Amount.ToString("F2")
        }));
}

DemoConsole.Section("Cycle protection");

var bundleA = new Bundle("Bundle A", 0m);
var bundleB = new Bundle("Bundle B", 0m);
bundleA.Add(bundleB);

try
{
    bundleB.Add(bundleA);
    DemoConsole.Success("Unexpected: the cycle was accepted.");
}
catch (InvalidOperationException ex)
{
    DemoConsole.Failure($"Rejected: {ex.Message}");
    DemoConsole.Note("Without this check, GetPrice() would recurse forever.");
}

DemoConsole.WaitForExit();

static Bundle Kit(string name, decimal discountPercent, params ICartItem[] items)
{
    var bundle = new Bundle(name, discountPercent);

    foreach (var item in items)
    {
        bundle.Add(item);
    }

    return bundle;
}
