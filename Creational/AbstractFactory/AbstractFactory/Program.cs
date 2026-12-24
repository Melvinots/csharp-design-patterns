using AbstractFactory.Factories;
using AbstractFactory.Interfaces;
using AbstractFactory.Models;
using AbstractFactory.Services;
using Shared;

DemoConsole.Title("Abstract Factory Pattern: Checkout in Three Markets");

// The same numbers in every market, to make the differences easy to compare. No currency is converted.
CartItem[] cart =
[
    new CartItem("Keyboard", 1000m),
    new CartItem("Mouse", 190m)
];

foreach (var countryCode in new[] { "PH", "DE", "US" })
{
    // Pick the market in one place, at runtime. Nothing below knows which one it got.
    IMarketFactory marketFactory = countryCode switch
    {
        "PH" => new PhilippinesMarketFactory(),
        "DE" => new GermanyMarketFactory(),
        "US" => new UnitedStatesMarketFactory(),
        _ => throw new InvalidOperationException($"The shop does not sell in '{countryCode}'.")
    };

    var checkout = new CheckoutService(marketFactory);

    DemoConsole.Section($"Receipt for {countryCode}");

    foreach (var line in checkout.CreateReceipt(cart))
    {
        DemoConsole.Info(line.Label, line.Amount);
    }

    Console.WriteLine();
}

DemoConsole.WaitForExit();
