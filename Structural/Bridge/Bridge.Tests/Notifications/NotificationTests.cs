using Bridge.Models;
using Bridge.Notifications;
using Bridge.Tests.Fakes;

namespace Bridge.Tests.Notifications;

public sealed class NotificationTests
{
    // ---------- What each notification says (no real channel involved)

    [Fact]
    public async Task OrderShipped_BuildsCorrectMessage()
    {
        var channel = new FakeChannel();
        var notification = new OrderShipped(1001, "DHL", channel);

        await notification.SendAsync("customer@example.com");

        Assert.Equal("customer@example.com", channel.Recipient);
        Assert.Equal(
            new Message(
                "Order #1001 has shipped",
                "Your order left our warehouse with DHL."),
            channel.ReceivedMessage);
    }

    [Fact]
    public async Task PaymentFailed_BuildsCorrectMessage()
    {
        var channel = new FakeChannel();
        var notification = new PaymentFailed(1002, 1250.50m, channel);

        await notification.SendAsync("customer@example.com");

        Assert.Equal(
            new Message(
                "Payment failed for order #1002",
                "We could not charge 1250.50. Please update your payment method."),
            channel.ReceivedMessage);
    }

    [Fact]
    public async Task PaymentFailed_AlwaysShowsTwoDecimals()
    {
        var channel = new FakeChannel();
        var notification = new PaymentFailed(1002, 99m, channel);

        await notification.SendAsync("customer@example.com");

        Assert.Contains("We could not charge 99.00.", channel.ReceivedMessage!.Body);
    }

    [Fact]
    public async Task PaymentFailed_UsesADecimalPoint_WhateverTheServerCulture()
    {
        var channel = new FakeChannel();
        var notification = new PaymentFailed(1002, 1250.50m, channel);

        using var culture = CultureScope.CommaDecimal();

        await notification.SendAsync("customer@example.com");

        Assert.Contains("We could not charge 1250.50.", channel.ReceivedMessage!.Body);
    }

    [Fact]
    public async Task Promo_BuildsCorrectMessage()
    {
        var channel = new FakeChannel();
        var notification = new Promo("SAVE20", 20, channel);

        await notification.SendAsync("customer@example.com");

        Assert.Equal(
            new Message(
                "20% off your next order",
                "Use code SAVE20 at checkout."),
            channel.ReceivedMessage);
    }

    // ---------- Delegation

    [Fact]
    public async Task Notification_ForwardsTheCancellationToken()
    {
        var channel = new FakeChannel();
        var notification = new OrderShipped(1001, "DHL", channel);

        using var cts = new CancellationTokenSource();

        await notification.SendAsync("user@example.com", cts.Token);

        Assert.Equal(cts.Token, channel.ReceivedToken);
    }

    // ---------- Input rules

    [Fact]
    public void Notification_RejectsNullChannel()
    {
        Assert.Throws<ArgumentNullException>(() => new OrderShipped(1001, "DHL", null!));
    }

    [Theory]
    [InlineData("")]
    [InlineData(" ")]
    [InlineData("\t")]
    public async Task Notification_RejectsBlankRecipient(string recipient)
    {
        var channel = new FakeChannel();
        var notification = new OrderShipped(1001, "DHL", channel);

        await Assert.ThrowsAsync<ArgumentException>(() => notification.SendAsync(recipient));

        Assert.Equal(0, channel.SendCount);
    }

    [Fact]
    public async Task Notification_RejectsNullRecipient()
    {
        var channel = new FakeChannel();
        var notification = new OrderShipped(1001, "DHL", channel);

        await Assert.ThrowsAnyAsync<ArgumentException>(() => notification.SendAsync(null!));

        Assert.Equal(0, channel.SendCount);
    }

    [Fact]
    public async Task Notification_WithBadRecipient_ReturnsFaultedTask_InsteadOfThrowingSynchronously()
    {
        var notification = new OrderShipped(1001, "DHL", new FakeChannel());

        // A fan-out such as recipients.Select(r => notification.SendAsync(r)) must not
        // blow up half way through building its list of tasks.
        Task? task = null;
        Exception? thrownSynchronously = null;

        try
        {
            task = notification.SendAsync(" ");
        }
        catch (Exception ex)
        {
            thrownSynchronously = ex;
        }

        Assert.Null(thrownSynchronously);
        await Assert.ThrowsAsync<ArgumentException>(() => task!);
    }

    [Fact]
    public async Task Notification_WhenTokenAlreadyCancelled_SendsNothing()
    {
        var channel = new FakeChannel();
        var notification = new OrderShipped(1001, "DHL", channel);

        using var cts = new CancellationTokenSource();
        cts.Cancel();

        await Assert.ThrowsAnyAsync<OperationCanceledException>(
            () => notification.SendAsync("user@example.com", cts.Token));

        Assert.Equal(0, channel.SendCount);
    }
}
