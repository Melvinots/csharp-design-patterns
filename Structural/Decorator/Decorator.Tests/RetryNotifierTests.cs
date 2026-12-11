using Decorator.Decorators;
using Decorator.Exceptions;
using Decorator.Models;
using Decorator.Tests.Fakes;

namespace Decorator.Tests
{
    public class RetryNotifierTests
    {
        private readonly Order _order = new() { Id = 1, PhoneNumber = "+639171234567" };
        private readonly FakeNotifier _inner = new();
        private readonly FakeNotificationDelay _delay = new();

        [Fact]
        public async Task NotifyAsync_FirstAttemptSucceeds_DoesNotRetryOrWait()
        {
            var sut = new RetryNotifier(_inner, _delay);

            await sut.NotifyAsync(_order, "Order confirmed");

            Assert.Equal(1, _inner.CallCount);
            Assert.Equal(0, _delay.CallCount);
        }

        [Fact]
        public async Task NotifyAsync_ProviderUnavailableTwice_SucceedsOnThirdAttemptWithGrowingDelays()
        {
            _inner.ExceptionToThrow = attempt =>
                attempt <= 2 ? new NotificationUnavailableException("Provider down.") : null;
            var sut = new RetryNotifier(_inner, _delay);

            await sut.NotifyAsync(_order, "Order confirmed");

            Assert.Equal(3, _inner.CallCount);
            Assert.Equal(
                new[] { TimeSpan.FromMilliseconds(200), TimeSpan.FromMilliseconds(400) },
                _delay.Delays);
        }

        [Fact]
        public async Task NotifyAsync_ProviderAlwaysUnavailable_StopsAfterThreeAttemptsAndThrowsTheLastError()
        {
            var lastError = new NotificationUnavailableException("Provider down.");
            _inner.ExceptionToThrow = attempt => attempt < 3 ? new NotificationUnavailableException("Provider down.") : lastError;
            var sut = new RetryNotifier(_inner, _delay);

            var thrown = await Assert.ThrowsAsync<NotificationUnavailableException>(
                () => sut.NotifyAsync(_order, "Order confirmed"));

            Assert.Same(lastError, thrown);
            Assert.Equal(3, _inner.CallCount);
            Assert.Equal(2, _delay.CallCount);
        }

        [Fact]
        public async Task NotifyAsync_InvalidNotification_IsNotRetried()
        {
            _inner.ExceptionToThrow = _ => new NotificationException("Invalid phone number.");
            var sut = new RetryNotifier(_inner, _delay);

            await Assert.ThrowsAsync<NotificationException>(() => sut.NotifyAsync(_order, "Order confirmed"));

            Assert.Equal(1, _inner.CallCount);
            Assert.Equal(0, _delay.CallCount);
        }

        [Fact]
        public async Task NotifyAsync_UnexpectedException_IsNotRetried()
        {
            _inner.ExceptionToThrow = _ => new InvalidOperationException("Bug.");
            var sut = new RetryNotifier(_inner, _delay);

            await Assert.ThrowsAsync<InvalidOperationException>(() => sut.NotifyAsync(_order, "Order confirmed"));

            Assert.Equal(1, _inner.CallCount);
        }

        [Fact]
        public async Task NotifyAsync_CustomAttemptsAndBaseDelay_AreHonoured()
        {
            _inner.ExceptionToThrow = _ => new NotificationUnavailableException("Provider down.");
            var sut = new RetryNotifier(_inner, _delay, maxAttempts: 5, baseDelay: TimeSpan.FromMilliseconds(100));

            await Assert.ThrowsAsync<NotificationUnavailableException>(() => sut.NotifyAsync(_order, "Order confirmed"));

            Assert.Equal(5, _inner.CallCount);
            Assert.Equal(
                new[]
                {
                    TimeSpan.FromMilliseconds(100),
                    TimeSpan.FromMilliseconds(200),
                    TimeSpan.FromMilliseconds(300),
                    TimeSpan.FromMilliseconds(400)
                },
                _delay.Delays);
        }

        [Theory]
        [InlineData(0)]
        [InlineData(-1)]
        public void Constructor_FewerThanOneAttempt_Throws(int maxAttempts)
        {
            Assert.Throws<ArgumentOutOfRangeException>(
                () => new RetryNotifier(_inner, _delay, maxAttempts));
        }

        [Fact]
        public async Task NotifyAsync_AlreadyCancelled_ThrowsAndDoesNotRetry()
        {
            using var cts = new CancellationTokenSource();
            cts.Cancel();
            var sut = new RetryNotifier(_inner, _delay);

            await Assert.ThrowsAnyAsync<OperationCanceledException>(
                () => sut.NotifyAsync(_order, "Order confirmed", cts.Token));

            Assert.Equal(0, _delay.CallCount);
        }

        [Fact]
        public async Task NotifyAsync_CancelledWhileWaitingToRetry_StopsRetrying()
        {
            using var cts = new CancellationTokenSource();
            _inner.ExceptionToThrow = _ =>
            {
                cts.Cancel();   // the caller gives up while the first attempt is failing
                return new NotificationUnavailableException("Provider down.");
            };
            var sut = new RetryNotifier(_inner, _delay);

            await Assert.ThrowsAnyAsync<OperationCanceledException>(
                () => sut.NotifyAsync(_order, "Order confirmed", cts.Token));

            Assert.Equal(1, _inner.CallCount);
        }
    }
}
