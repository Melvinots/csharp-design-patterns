using Decorator.Decorators;
using Decorator.Infrastructure;
using Decorator.Interfaces;
using Decorator.Services;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.DependencyInjection.Extensions;
using Microsoft.Extensions.Logging;

namespace Decorator.Extensions
{
    public static class NotificationServiceCollectionExtensions
    {
        /// <summary>
        /// Registers <see cref="INotifier"/> as: Logging -> Retry -> Deduplicating -> SMS (outermost first).
        /// The caller must register <see cref="ISmsGateway"/> and logging.
        /// <para>
        /// Why this order: Logging is outermost, so it writes one entry per request rather than one per
        /// attempt. Retry sits outside Deduplicating, so every attempt re-checks "already sent?": if a
        /// duplicate request succeeds while this one is waiting to retry, the retry skips instead of
        /// sending twice. Deduplicating sits next to the real sender, so it records a notification only
        /// after the provider accepted it.
        /// </para>
        /// <para>
        /// It is registered as a singleton on purpose: <see cref="DeduplicatingNotifier"/> remembers what
        /// it sent, and a transient registration would give every consumer its own empty memory.
        /// </para>
        /// </summary>
        public static IServiceCollection AddNotifications(this IServiceCollection services)
        {
            services.TryAddSingleton(TimeProvider.System);
            services.AddSingleton<INotificationDelay, NotificationDelay>();
            services.AddSingleton<SmsNotifier>();

            services.AddSingleton<INotifier>(sp =>
            {
                INotifier notifier = sp.GetRequiredService<SmsNotifier>();

                notifier = new DeduplicatingNotifier(
                    notifier,
                    sp.GetRequiredService<TimeProvider>(),
                    sp.GetRequiredService<ILogger<DeduplicatingNotifier>>());

                notifier = new RetryNotifier(
                    notifier,
                    sp.GetRequiredService<INotificationDelay>());

                return new LoggingNotifier(
                    notifier,
                    sp.GetRequiredService<ILogger<LoggingNotifier>>());
            });

            return services;
        }
    }
}
