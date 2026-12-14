using Decorator.Decorators;
using Decorator.Infrastructure;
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
builder.Services.AddSingleton<INotificationDelay, NotificationDelay>();
builder.Services.AddSingleton(TimeProvider.System);
builder.Services.AddTransient<SmsNotifier>();

// Compose the decorators.
builder.Services.AddTransient<INotifier>(sp =>
{
    INotifier notifier = sp.GetRequiredService<SmsNotifier>();

    notifier = new DeduplicatingNotifier(
        notifier,
        sp.GetRequiredService<TimeProvider>(),
        sp.GetRequiredService<ILogger<DeduplicatingNotifier>>());

    notifier = new RetryNotifier(
        notifier,
        sp.GetRequiredService<INotificationDelay>());

    notifier = new LoggingNotifier(
        notifier,
        sp.GetRequiredService<ILogger<LoggingNotifier>>());

    return notifier;
});

using var host = builder.Build();

DemoConsole.Title("Decorator Pattern: Notification Enhancement Demo");

var notifier = host.Services.GetRequiredService<INotifier>();

var order = new Order
{
    Id = 1001,
    PhoneNumber = "+639171234567"
};

const string message = "Your order has been confirmed!";

DemoConsole.Section("--- First notification ---");

await notifier.NotifyAsync(order, message);

DemoConsole.Section("--- Duplicate notification ---");

await notifier.NotifyAsync(order, message);

DemoConsole.Section("--- Different notification ---");

await notifier.NotifyAsync(order, "Your order is ready for shipping!");

DemoConsole.WaitForExit();