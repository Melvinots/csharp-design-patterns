using Bridge.Delivery;
using Bridge.Models;

namespace Bridge.Channels;

/// <summary>
/// Shared plumbing for the simulated channels: validation, cancellation and recording.
/// A subclass only decides how a <see cref="Message"/> looks on its channel.
/// </summary>
public abstract class SimulatedChannel(IChannelDeliverySink sink) : INotificationChannel
{
    private readonly IChannelDeliverySink _sink =
        sink ?? throw new ArgumentNullException(nameof(sink));

    // async so that bad input comes back as a faulted Task, not a synchronous throw.
    public async Task SendAsync(string recipient, Message message, CancellationToken ct = default)
    {
        ArgumentException.ThrowIfNullOrWhiteSpace(recipient);
        ArgumentNullException.ThrowIfNull(message);

        // Check cancellation before recording anything.
        ct.ThrowIfCancellationRequested();

        _sink.Record(CreateDelivery(recipient, message));

        // SIMULATED: a real channel would await the network call here.
        await Task.CompletedTask;
    }

    protected abstract ChannelDelivery CreateDelivery(string recipient, Message message);

    /// <summary>
    /// Cuts <paramref name="text"/> to at most <paramref name="maxLength"/> characters, ending with "…".
    /// Never leaves half of an emoji behind, so the result can be one character short.
    /// </summary>
    protected static string Truncate(string text, int maxLength)
    {
        if (text.Length <= maxLength)
            return text;

        int keep = maxLength - 1;

        // An emoji is two UTF-16 characters. Do not cut between them.
        if (char.IsHighSurrogate(text[keep - 1]))
            keep--;

        return text[..keep] + "…";
    }
}
