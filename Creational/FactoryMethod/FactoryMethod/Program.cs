using FactoryMethod.Integrations.GCash;
using FactoryMethod.Integrations.Stripe;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Hosting;
using Microsoft.Extensions.Options;

// Required packages:
// Microsoft.Extensions.Hosting
// Microsoft.Extensions.Options.DataAnnotations

// Secrets: appsettings.json holds empty values only.
//   Local:      dotnet user-secrets set "StripeClient:ApiKey" "<key>"   (always loaded here, and they win over environment variables)
//   Production: environment variables, e.g. StripeClient__ApiKey

var builder = Host.CreateApplicationBuilder(args);

builder.Configuration.AddUserSecrets<Program>();

builder.Services.AddOptions<StripeClientOptions>()
    .Bind(builder.Configuration.GetSection(StripeClientOptions.SectionName))
    .ValidateDataAnnotations()
    .ValidateOnStart();

builder.Services.AddOptions<GCashGatewayOptions>()
    .Bind(builder.Configuration.GetSection(GCashGatewayOptions.SectionName))
    .ValidateDataAnnotations()
    .ValidateOnStart();

builder.Services.AddTransient<StripeClient>(sp =>
{
    var options = sp.GetRequiredService<IOptions<StripeClientOptions>>().Value;
    return new StripeClient(options.ApiKey);
});

builder.Services.AddTransient<GCashGateway>(sp =>
{
    var options = sp.GetRequiredService<IOptions<GCashGatewayOptions>>().Value;
    return new GCashGateway(options.MerchantId, options.MerchantSecret);
});

builder.Services.AddTransient<CheckoutService>();
builder.Services.AddTransient<IPaymentFactory, PaymentFactory>();
builder.Services.AddTransient<IPayment, CardPayment>();
builder.Services.AddTransient<IPayment, GCashPayment>();
builder.Services.AddTransient<IPayment, CashOnDeliveryPayment>();



using var host = builder.Build();
await host.StartAsync();

var checkoutService = host.Services.GetRequiredService<CheckoutService>();

DemoConsole.Title("Factory Method Pattern: Payment Processing Demo");

var rows = new List<string[]>();

foreach (var method in new[] { PaymentMethod.Card, PaymentMethod.GCash, PaymentMethod.CashOnDelivery })
{
    var order = new Order { CardToken = "token123", MobileNumber = "1234567890", Total = 100.00m, Status = OrderStatus.Pending };

    DemoConsole.Section($"Paying with {method}");
    DemoConsole.Info("Status before", order.Status);

    var result = await checkoutService.PayAsync(order, method);

    if (result.IsSuccess) DemoConsole.Success("Payment succeeded");
    else DemoConsole.Failure("Payment failed");

    DemoConsole.Info("Status after", order.Status);
    Console.WriteLine();

    rows.Add([method.ToString(), result.IsSuccess ? "Yes" : "No", order.Status.ToString()]);
}

DemoConsole.Section("Summary");
DemoConsole.Table(["Method", "Success", "Order Status"], rows);

await host.StopAsync();
DemoConsole.WaitForExit();