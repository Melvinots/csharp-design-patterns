namespace Facade.Interfaces
{
    public interface INotifier
    {
        Task NotifyAsync(string customerId, string message, CancellationToken ct);
    }
}
