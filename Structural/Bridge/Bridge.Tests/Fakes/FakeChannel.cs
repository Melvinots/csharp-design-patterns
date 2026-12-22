using Bridge.Channels;
using Bridge.Models;

namespace Bridge.Tests.Fakes;

/// <summary>A test-only channel that records exactly what a notification hands to it.</summary>
public sealed class FakeChannel : INotificationChannel
{
    public int SendCount { get; private set; }

    public string? Recipient { get; private set; }

    public Message? ReceivedMessage { get; private set; }

    public CancellationToken ReceivedToken { get; private set; }

    public Task SendAsync(string recipient, Message message, CancellationToken ct = default)
    {
        SendCount++;
        Recipient = recipient;
        ReceivedMessage = message;
        ReceivedToken = ct;

        return Task.CompletedTask;
    }
}
