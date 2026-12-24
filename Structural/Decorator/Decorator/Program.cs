using Decorator.Extensions;
using Decorator.Interfaces;
using Decorator.Models;
using Decorator.Services;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Hosting;
using Microsoft.Extensions.Logging;
using Shared;

var builder = Host.CreateApplicationBuilder(args);

builder.Logging.AddSimpleConsole(options =>
{
    options.SingleLine = true;
    options.TimestampFormat = "HH:mm:ss ";
});

builder.Services.AddSingleton<ISmsGateway, ConsoleSmsGateway>();
builder.Services.AddSingleton(TimeProvider.System);
builder.Services.AddNotifications();   // composes the decorators, see NotificationServiceCollectionExtensions

using var host = builder.Build();

DemoConsole.Title("Decorator Pattern: Notification Enhancement Demo");

var notifier = host.Services.GetRequiredService<INotifier>();

var order = new Order
{
    Id = 1001,
    PhoneNumber = "+639171234567"
};

const string message = "Your order has been confirmed!";

DemoConsole.Section("First notification (the provider fails once, then succeeds)");

await notifier.NotifyAsync(order, message);

DemoConsole.Section("Duplicate notification");

await notifier.NotifyAsync(order, message);

DemoConsole.Section("Duplicate requested by a different consumer");

// Another part of the application asks for INotifier. It gets the same shared object, so this is skipped too.
var otherConsumer = host.Services.GetRequiredService<INotifier>();

await otherConsumer.NotifyAsync(order, message);

DemoConsole.Section("Different notification");

await notifier.NotifyAsync(order, "Your order is ready for shipping!");

DemoConsole.WaitForExit();
