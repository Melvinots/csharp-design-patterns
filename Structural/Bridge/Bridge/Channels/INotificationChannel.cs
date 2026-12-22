using Bridge.Models;

namespace Bridge.Channels;

/// <summary>
/// The Implementor: decides HOW a message is delivered. The only thing notifications know about channels.
/// </summary>
public interface INotificationChannel
{
    Task SendAsync(string recipient, Message message, CancellationToken ct = default);
}
