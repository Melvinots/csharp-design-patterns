using System.Diagnostics;
using Decorator.Interfaces;
using Decorator.Models;
using Microsoft.Extensions.Logging;

namespace Decorator.Decorators
{
    /// <summary>
    /// Logs the start, outcome and duration of each notification, then rethrows any failure unchanged.
    /// Logs only the order id: phone numbers and message text are personal data and stay out of logs.
    /// </summary>
    public sealed class LoggingNotifier(INotifier inner, ILogger<LoggingNotifier> logger) : INotifier
    {
        public async Task NotifyAsync(Order order, string message, CancellationToken ct = default)
        {
            ArgumentNullException.ThrowIfNull(order);

            var started = Stopwatch.GetTimestamp();

            logger.LogInformation("Sending notification for Order {OrderId}", order.Id);

            try
            {
                await inner.NotifyAsync(order, message, ct);

                logger.LogInformation(
                    "Notification succeeded for Order {OrderId}. Duration: {ElapsedMs} ms",
                    order.Id,
                    Stopwatch.GetElapsedTime(started).TotalMilliseconds);
            }
            catch (OperationCanceledException)
            {
                // Cancellation is a request from the caller, not a failure: no error entry.
                logger.LogInformation(
                    "Notification cancelled for Order {OrderId}. Duration: {ElapsedMs} ms",
                    order.Id,
                    Stopwatch.GetElapsedTime(started).TotalMilliseconds);

                throw;
            }
            catch (Exception ex)
            {
                logger.LogError(
                    ex,
                    "Notification failed for Order {OrderId}. Duration: {ElapsedMs} ms",
                    order.Id,
                    Stopwatch.GetElapsedTime(started).TotalMilliseconds);

                throw;
            }
        }
    }
}
