using Decorator.Decorators;
using Decorator.Exceptions;
using Decorator.Models;
using Decorator.Tests.Fakes;

namespace Decorator.Tests
{
    public class DeduplicatingNotifierTests
    {
        private const string Message = "Order confirmed";

        private readonly Order _order = new() { Id = 1, PhoneNumber = "+639171234567" };
        private readonly FakeNotifier _inner = new();
        private readonly FakeTimeProvider _time = new(DateTimeOffset.Parse("2026-12-11T10:00:00Z"));
        private readonly FakeLogger<DeduplicatingNotifier> _logger = new();
        private readonly DeduplicatingNotifier _sut;

        public DeduplicatingNotifierTests()
        {
            _sut = new DeduplicatingNotifier(_inner, _time, _logger);
        }

        [Fact]
        public async Task NotifyAsync_SameNotificationWithinTheWindow_IsSkipped()
        {
            await _sut.NotifyAsync(_order, Message);
            await _sut.NotifyAsync(_order, Message);

            Assert.Equal(1, _inner.CallCount);
            Assert.Contains(_logger.Entries, e => e.Message.Contains("skipped") && e.Message.Contains("1"));
        }

        [Fact]
        public async Task NotifyAsync_JustBeforeTheWindowEnds_IsStillSkipped()
        {
            await _sut.NotifyAsync(_order, Message);

            _time.Advance(DeduplicatingNotifier.DeduplicationWindow - TimeSpan.FromSeconds(1));
            await _sut.NotifyAsync(_order, Message);

            Assert.Equal(1, _inner.CallCount);
        }

        [Fact]
        public async Task NotifyAsync_ExactlyWhenTheWindowEnds_IsSentAgain()
        {
            await _sut.NotifyAsync(_order, Message);

            _time.Advance(DeduplicatingNotifier.DeduplicationWindow);
            await _sut.NotifyAsync(_order, Message);

            Assert.Equal(2, _inner.CallCount);
        }

        [Fact]
        public async Task NotifyAsync_DifferentMessageForTheSameOrder_IsNotADuplicate()
        {
            await _sut.NotifyAsync(_order, "Order confirmed");
            await _sut.NotifyAsync(_order, "Order shipped");

            Assert.Equal(2, _inner.CallCount);
        }

        [Fact]
        public async Task NotifyAsync_SameMessageForADifferentOrder_IsNotADuplicate()
        {
            await _sut.NotifyAsync(_order, Message);
            await _sut.NotifyAsync(new Order { Id = 2, PhoneNumber = "+639171234567" }, Message);

            Assert.Equal(2, _inner.CallCount);
        }

        [Fact]
        public async Task NotifyAsync_FailedSend_IsNotRecordedSoTheNextAttemptSends()
        {
            _inner.ExceptionToThrow = call =>
                call == 1 ? new NotificationUnavailableException("Provider down.") : null;

            await Assert.ThrowsAsync<NotificationUnavailableException>(() => _sut.NotifyAsync(_order, Message));
            await _sut.NotifyAsync(_order, Message);   // sends: the failure was not recorded
            await _sut.NotifyAsync(_order, Message);   // skipped: the success was recorded

            Assert.Equal(2, _inner.CallCount);
        }

        [Fact]
        public async Task NotifyAsync_ConcurrentDuplicates_SendOnlyOnce()
        {
            _inner.Delay = TimeSpan.FromMilliseconds(50);   // keep the first send in flight while the others arrive

            await Task.WhenAll(Enumerable.Range(0, 10).Select(_ => _sut.NotifyAsync(_order, Message)));

            Assert.Equal(1, _inner.CallCount);
        }

        [Fact]
        public async Task NotifyAsync_AfterTheWindow_ForgetsOldNotificationsSoMemoryDoesNotGrow()
        {
            for (var id = 1; id <= 50; id++)
            {
                await _sut.NotifyAsync(new Order { Id = id, PhoneNumber = "+639171234567" }, Message);
            }

            Assert.Equal(50, _sut.TrackedNotificationCount);

            _time.Advance(DeduplicatingNotifier.DeduplicationWindow + TimeSpan.FromMinutes(1));
            await _sut.NotifyAsync(new Order { Id = 999, PhoneNumber = "+639171234567" }, Message);

            Assert.Equal(1, _sut.TrackedNotificationCount);
        }

        [Fact]
        public async Task NotifyAsync_NullOrder_Throws()
        {
            await Assert.ThrowsAsync<ArgumentNullException>(() => _sut.NotifyAsync(null!, Message));
        }
    }
}
