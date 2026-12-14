using Facade.Enums;
using Facade.Interfaces;
using Facade.Services;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Hosting;
using Shared;

var builder = Host.CreateApplicationBuilder(args);

// The facade: one front door.
builder.Services.AddScoped<ICancellationService, CancellationService>();

// The subsystems behind it. The simulated repository, shipping and payments stand in for a database and
// external services that remember things between requests, so they are singletons here.
// A real EF-based repository would be scoped.
builder.Services.AddSingleton<IOrderRepository, InMemoryOrderRepository>();
builder.Services.AddSingleton<IShippingService, ShippingService>();
builder.Services.AddSingleton<IPaymentGateway, PaymentGateway>();
builder.Services.AddScoped<IInventoryService, InventoryService>();
builder.Services.AddScoped<ILoyaltyService, LoyaltyService>();
builder.Services.AddScoped<INotifier, Notifier>();

using var host = builder.Build();

DemoConsole.Title("Facade Pattern: Order Cancellation Demo");

var scenarios = new (int OrderId, string Description)[]
{
    (1, "Paid order with a shipment that has not left"),
    (1, "The same order again (cancelling twice is safe)"),
    (2, "Pending order: no charge and no shipment"),
    (3, "Order that has already shipped"),
    (99, "Order that does not exist")
};

foreach (var (orderId, description) in scenarios)
{
    // One scope per request, as in a web app.
    using var scope = host.Services.CreateScope();
    var cancellation = scope.ServiceProvider.GetRequiredService<ICancellationService>();

    DemoConsole.Section($"Order #{orderId}: {description}");

    var result = await cancellation.CancelOrderAsync(orderId, "Customer requested cancellation", CancellationToken.None);

    Console.WriteLine();

    if (result.Status == CancellationStatus.Success)
    {
        DemoConsole.Success($"{result.Status}");
    }
    else
    {
        DemoConsole.Failure($"{result.Status}");
    }

    Console.WriteLine();
}

DemoConsole.WaitForExit();
