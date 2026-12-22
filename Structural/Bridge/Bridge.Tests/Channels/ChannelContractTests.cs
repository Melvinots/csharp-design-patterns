using Bridge.Delivery;
using Bridge.Models;

namespace Bridge.Tests.Channels;

/// <summary>
/// What EVERY channel must do, whatever it looks like on the wire.
/// Runs against every channel listed in <see cref="TestData"/>.
/// </summary>
public sealed class ChannelContractTests
{
    private static readonly Message AnyMessage = new("Title", "Body");

    [Theory]
    [MemberData(nameof(TestData.ChannelNames), MemberType = typeof(TestData))]
    public async Task Channel_RejectsBlankRecipient_AndRecordsNothing(string channelName)
    {
        var sink = new InMemoryDeliverySink();
        var channel = TestData.ChannelFactories[channelName](sink);

        foreach (var recipient in new[] { "", " ", "\t" })
        {
            await Assert.ThrowsAsync<ArgumentException>(
                () => channel.SendAsync(recipient, AnyMessage));
        }

        await Assert.ThrowsAnyAsync<ArgumentException>(
            () => channel.SendAsync(null!, AnyMessage));

        Assert.Empty(sink.Deliveries);
    }

    [Theory]
    [MemberData(nameof(TestData.ChannelNames), MemberType = typeof(TestData))]
    public async Task Channel_RejectsNullMessage_AndRecordsNothing(string channelName)
    {
        var sink = new InMemoryDeliverySink();
        var channel = TestData.ChannelFactories[channelName](sink);

        await Assert.ThrowsAsync<ArgumentNullException>(
            () => channel.SendAsync("user@example.com", null!));

        Assert.Empty(sink.Deliveries);
    }

    [Theory]
    [MemberData(nameof(TestData.ChannelNames), MemberType = typeof(TestData))]
    public async Task Channel_WhenTokenAlreadyCancelled_RecordsNothing(string channelName)
    {
        var sink = new InMemoryDeliverySink();
        var channel = TestData.ChannelFactories[channelName](sink);

        using var cts = new CancellationTokenSource();
        cts.Cancel();

        await Assert.ThrowsAnyAsync<OperationCanceledException>(
            () => channel.SendAsync("user@example.com", AnyMessage, cts.Token));

        Assert.Empty(sink.Deliveries);
    }

    [Theory]
    [MemberData(nameof(TestData.ChannelNames), MemberType = typeof(TestData))]
    public async Task Channel_WithBadRecipient_ReturnsFaultedTask_InsteadOfThrowingSynchronously(string channelName)
    {
        var channel = TestData.ChannelFactories[channelName](new InMemoryDeliverySink());

        Task? task = null;
        Exception? thrownSynchronously = null;

        try
        {
            task = channel.SendAsync(" ", AnyMessage);
        }
        catch (Exception ex)
        {
            thrownSynchronously = ex;
        }

        Assert.Null(thrownSynchronously);
        await Assert.ThrowsAsync<ArgumentException>(() => task!);
    }

    [Theory]
    [MemberData(nameof(TestData.ChannelNames), MemberType = typeof(TestData))]
    public void Channel_RejectsNullSink(string channelName)
    {
        Assert.Throws<ArgumentNullException>(
            () => TestData.ChannelFactories[channelName](null!));
    }
}
