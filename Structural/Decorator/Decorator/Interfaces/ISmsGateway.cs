namespace Decorator.Interfaces
{
    public interface ISmsGateway
    {
        Task SendAsync(string phoneNumber, string message, CancellationToken ct = default);
    }
}
