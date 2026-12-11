using Decorator.Exceptions;
using Decorator.Extensions;
using Decorator.Interfaces;
using Decorator.Models;
using Decorator.Tests.Fakes;
using Microsoft.Extensions.DependencyInjection;

namespace Decorator.Tests
{
    /// <summary>Tests the assembled pipeline from <c>AddNotifications</c>: Logging, Retry, Deduplicating, SMS.</summary>
    public class NotificationCompositionTests
    {
        private readonly Order _order = new() { Id = 1001, PhoneNumber = "+639171234567" };
        private readonly FakeSmsGateway _gateway = new();
        private readonly FakeTimeProvider _time = new(DateTimeOffset.Parse("2026-12-11T10:00:00Z"));
        private readonly FakeNotificationDelay _delay = new();
        private readonly ServiceProvider _provider;

        public NotificationCompositionTests()
        {
            var services = new ServiceCollection();
            services.AddLogging();
            services.AddSingleton<ISmsGateway>(_gateway);
            services.AddSingleton<TimeProvider>(_time);
            services.AddNotifications();
            services.AddSingleton<INotificationDelay>(_delay);   // registered last, so it replaces the real delay

            _provider = services.BuildServiceProvider();
        }

        [Fact]
        public void INotifier_IsASingleton_SoEveryConsumerSharesTheSameDeduplicationMemory()
        {
            var first = _provider.GetRequiredService<INotifier>();
            var second = _provider.GetRequiredService<INotifier>();

            Assert.Same(first, second);
        }

        [Fact]
        public async Task SameNotificationFromTwoConsumers_IsSentOnce()
        {
            var consumerA = _provider.GetRequiredService<INotifier>();
            var consumerB = _provider.GetRequiredService<INotifier>();

            await consumerA.NotifyAsync(_order, "Order confirmed");
            await consumerB.NotifyAsync(_order, "Order confirmed");

            Assert.Single(_gateway.Sent);
        }

        [Fact]
        public async Task TemporaryProviderFailure_IsRetriedAndTheMessageIsSentOnce()
        {
            _gateway.ExceptionToThrow = attempt =>
                attempt == 1 ? new NotificationUnavailableException("Provider down.") : null;
            var notifier = _provider.GetRequiredService<INotifier>();

            await notifier.NotifyAsync(_order, "Order confirmed");

            Assert.Equal(2, _gateway.Attempts);
            Assert.Single(_gateway.Sent);
            Assert.Equal(new[] { TimeSpan.FromMilliseconds(200) }, _delay.Delays);
        }

        [Fact]
        public async Task InvalidNotification_IsNotRetried()
        {
            var notifier = _provider.GetRequiredService<INotifier>();

            await Assert.ThrowsAsync<NotificationException>(
                () => notifier.NotifyAsync(new Order { Id = 1, PhoneNumber = "" }, "Order confirmed"));

            Assert.Equal(0, _gateway.Attempts);
            Assert.Equal(0, _delay.CallCount);
        }

        [Fact]
        public async Task SameNotificationAfterTheWindow_IsSentAgain()
        {
            var notifier = _provider.GetRequiredService<INotifier>();

            await notifier.NotifyAsync(_order, "Order confirmed");
            _time.Advance(TimeSpan.FromMinutes(10));
            await notifier.NotifyAsync(_order, "Order confirmed");

            Assert.Equal(2, _gateway.Sent.Count);
        }
    }
}
