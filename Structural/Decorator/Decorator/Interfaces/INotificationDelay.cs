namespace Decorator.Interfaces
{
    /// <summary>A seam over <c>Task.Delay</c> so retry tests do not really wait.</summary>
    public interface INotificationDelay
    {
        Task DelayAsync(TimeSpan delay, CancellationToken ct = default);
    }
}
