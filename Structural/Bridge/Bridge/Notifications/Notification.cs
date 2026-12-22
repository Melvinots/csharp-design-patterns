using Bridge.Channels;
using Bridge.Models;

namespace Bridge.Notifications;

/// <summary>
/// The Abstraction: decides WHAT is said. It holds a channel (the bridge) and hands the
/// message to it. It never checks which channel it has, so every notification works with
/// every channel, and a new channel needs no change here.
/// </summary>
public abstract class Notification
{
    private readonly INotificationChannel _channel;

    protected Notification(INotificationChannel channel)
    {
        _channel = channel
            ?? throw new ArgumentNullException(nameof(channel));
    }

    protected abstract Message BuildMessage();

    // async so that bad input comes back as a faulted Task, like every other failure,
    // instead of throwing before the caller has a Task to await.
    public async Task SendAsync(string recipient, CancellationToken ct = default)
    {
        ArgumentException.ThrowIfNullOrWhiteSpace(recipient);

        ct.ThrowIfCancellationRequested();

        Message message = BuildMessage();

        await _channel.SendAsync(recipient, message, ct);
    }
}
