using System.Globalization;
using Microsoft.Extensions.DependencyInjection;
using Shared;
using Singleton.Catalog;
using Singleton.Shop;

const int Keyboard = 1;

DemoConsole.Title("Singleton Pattern: One Product Catalog for Everyone");

// ---------- 1. The singleton

DemoConsole.Section("One catalog for everyone (AddSingleton)");

var loader = new SimulatedProductLoader();

using var provider = new ServiceCollection()
    .AddProductCatalog(loader)
    .AddTransient<PriceTag>()
    .AddTransient<CartLine>()
    .BuildServiceProvider();

// Load the products before anyone reads them.
await provider.GetRequiredService<IProductCatalog>().RefreshAsync(CancellationToken.None);

var priceTag = provider.GetRequiredService<PriceTag>();
var cartLine = provider.GetRequiredService<CartLine>();

DemoConsole.Info("Same catalog?", YesNo(ReferenceEquals(priceTag.Catalog, cartLine.Catalog)));
DemoConsole.Info("Times loaded", loader.LoadCount);
ShowPrices();

// ---------- 2. What happens without it

DemoConsole.Section("Without a singleton (AddTransient)");

var otherLoader = new SimulatedProductLoader();

using var otherProvider = new ServiceCollection()
    .AddSingleton<IProductLoader>(otherLoader)
    .AddTransient<IProductCatalog, InMemoryProductCatalog>()
    .BuildServiceProvider();

var firstCatalog = otherProvider.GetRequiredService<IProductCatalog>();
var secondCatalog = otherProvider.GetRequiredService<IProductCatalog>();

await firstCatalog.RefreshAsync(CancellationToken.None);
await secondCatalog.RefreshAsync(CancellationToken.None);

DemoConsole.Info("Same catalog?", YesNo(ReferenceEquals(firstCatalog, secondCatalog)));
DemoConsole.Info("Times loaded", otherLoader.LoadCount);
DemoConsole.Note("Every consumer would have to load all products again, and could show an older price.");
Console.WriteLine();

// ---------- 3. and 4. Refreshing the shared catalog

DemoConsole.Section("The price changes to 1750");

loader.ChangePrice(Keyboard, 1750m);
DemoConsole.Step("Before", "the refresh");
ShowPrices();

await provider.GetRequiredService<IProductCatalog>().RefreshAsync(CancellationToken.None);
DemoConsole.Step("After", "one refresh");
ShowPrices();

DemoConsole.Section("A refresh fails");

loader.IsOffline = true;

try
{
    await provider.GetRequiredService<IProductCatalog>().RefreshAsync(CancellationToken.None);
}
catch (InvalidOperationException exception)
{
    DemoConsole.Failure(exception.Message);
}

DemoConsole.Note("The catalog keeps the last good prices:");
ShowPrices();

// ---------- 5. Threads

DemoConsole.Section("1000 parallel requests to a new container");

using var busyProvider = new ServiceCollection()
    .AddProductCatalog(new SimulatedProductLoader())
    .BuildServiceProvider();

var received = new IProductCatalog[1000];
Parallel.For(0, received.Length, i => received[i] = busyProvider.GetRequiredService<IProductCatalog>());

DemoConsole.Info("Catalogs created", received.Distinct(ReferenceEqualityComparer.Instance).Count());

DemoConsole.WaitForExit();

void ShowPrices()
{
    DemoConsole.Info("Price tag", priceTag.TextFor(Keyboard));
    DemoConsole.Info("Cart, 2 pieces", cartLine.TotalFor(Keyboard, quantity: 2).ToString("F2", CultureInfo.InvariantCulture));
    Console.WriteLine();
}

static string YesNo(bool value) => value ? "Yes" : "No";
