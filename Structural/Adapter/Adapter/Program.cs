using Adapter.Adapters;
using Adapter.Exceptions;
using Adapter.Interfaces;
using Adapter.Models;
using Adapter.Services;
using Adapter.Vendor.Swift;
using Microsoft.Extensions.DependencyInjection;
using Shared;

var services = new ServiceCollection();

// One adapter per carrier, registered under a key. DI builds them; the factory selects one at runtime.
// Singleton assumes the vendor clients are stateless and thread-safe. Check the vendor's docs before
// doing this with a real SDK, and use Scoped or Transient if in doubt.
services.AddKeyedSingleton<IShippingRateProvider>(Carrier.Legacy, (_, _) => new LegacyShippingRateAdapter());
services.AddKeyedSingleton<IShippingRateProvider>(Carrier.Swift, (_, _) => new SwiftShippingRateAdapter(new SwiftShip()));

services.AddSingleton<IShippingRateProviderFactory, ShippingRateProviderFactory>();
services.AddTransient<CheckoutService>();

await using var provider = services.BuildServiceProvider(new ServiceProviderOptions
{
    ValidateOnBuild = true,
    ValidateScopes = true
});


DemoConsole.Title("Adapter Pattern: Shipping Rate Integration Demo");
DemoConsole.Section($"Calculating shipping rates...");

var checkout = provider.GetRequiredService<CheckoutService>();

foreach (var carrier in Enum.GetValues<Carrier>())
{
    var rate = await checkout.CalculateShippingAsync(carrier, "1000", "4000", 2.5);
    DemoConsole.Info($"{carrier,-7}",  $"2.5 kg, 1000 -> 4000: {rate.Amount:F2} {rate.Currency}");
}

try
{
    DemoConsole.Info($"{Carrier.Swift,-7}", $"0 kg, 1000 -> 4000");
    await checkout.CalculateShippingAsync(Carrier.Swift, "1000", "4000", 0);
}
catch (ArgumentOutOfRangeException ex)
{
    // The same rule applies to every carrier, because the service validates before any adapter runs.
    DemoConsole.Info("Rejected before reaching any carrier", $"{ex.ParamName}");
}
catch (ShippingRateProviderException ex)
{
    DemoConsole.Info("Carrier problem", $"{ex.Message}");
}

DemoConsole.WaitForExit();
