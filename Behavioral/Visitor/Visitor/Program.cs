using System.Globalization;
using Shared;
using Visitor.Items;
using Visitor.Visitors;

DemoConsole.Title("Visitor Pattern: Questions About a Cart");

ICartItem[] cart =
[
    new PhysicalProduct("Coffee Grinder", 1200m, weightKg: 1.5m),
    new PhysicalProduct("Coffee Beans", 450m, weightKg: 0.5m),
    new DigitalProduct("Barista Video Course", 800m),
    new GiftCard(500m)
];

var tax = new TaxCalculator();
var weight = new ShippingWeight();
var customs = new CustomsForm();

DemoConsole.Section("Two visitors look at every item");

DemoConsole.Table(
    ["Item", "Price", "Tax", "Weight (kg)"],
    cart.Select(item => new[]
    {
        item.Name,
        Text(item.Price),
        Text(item.Accept(tax)),
        Text(item.Accept(weight))
    }));

DemoConsole.Info("Total tax", Text(cart.Sum(item => item.Accept(tax))));
DemoConsole.Info("Parcel weight", $"{Text(cart.Sum(item => item.Accept(weight)))} kg");
Console.WriteLine();

DemoConsole.Section("A third one writes the customs form");

foreach (var line in cart.Select(item => item.Accept(customs)).OfType<string>())
    DemoConsole.Success(line);

DemoConsole.Note("Three operations, and no item class knows about tax, parcels or customs.");

DemoConsole.WaitForExit();

static string Text(decimal value) => value.ToString("F2", CultureInfo.InvariantCulture);
