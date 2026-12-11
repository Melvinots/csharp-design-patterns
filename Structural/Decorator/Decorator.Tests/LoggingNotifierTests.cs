using Decorator.Decorators;
using Decorator.Models;
using Decorator.Tests.Fakes;
using Microsoft.Extensions.Logging;

namespace Decorator.Tests
{
    public class LoggingNotifierTests
    {
        private const string Phone = "+639171234567";
        private const string Message = "Order confirmed";

        private readonly Order _order = new() { Id = 1001, PhoneNumber = Phone };
        private readonly FakeNotifier _inner = new();
        private readonly FakeLogger<LoggingNotifier> _logger = new();
        private readonly LoggingNotifier _sut;

        public LoggingNotifierTests()
        {
            _sut = new LoggingNotifier(_inner, _logger);
        }

        [Fact]
        public async Task NotifyAsync_Success_LogsStartAndSuccessWithOrderId()
        {
            await _sut.NotifyAsync(_order, Message);

            Assert.Equal(1, _inner.CallCount);
            Assert.Equal(2, _logger.Entries.Count);
            Assert.Equal(LogLevel.Information, _logger.Entries[0].Level);
            Assert.Contains("Sending", _logger.Entries[0].Message);
            Assert.Contains("1001", _logger.Entries[0].Message);
            Assert.Equal(LogLevel.Information, _logger.Entries[1].Level);
            Assert.Contains("succeeded", _logger.Entries[1].Message);
            Assert.Contains("1001", _logger.Entries[1].Message);
        }

        [Fact]
        public async Task NotifyAsync_Success_NeverLogsThePhoneNumberOrMessageText()
        {
            await _sut.NotifyAsync(_order, Message);

            foreach (var entry in _logger.Entries)
            {
                Assert.DoesNotContain(Phone, entry.Message);
                Assert.DoesNotContain(Message, entry.Message);
            }
        }

        [Fact]
        public async Task NotifyAsync_Failure_LogsErrorWithTheExceptionAndRethrowsTheSameOne()
        {
            var failure = new InvalidOperationException("SMS sending failed.");
            _inner.ExceptionToThrow = _ => failure;

            var thrown = await Assert.ThrowsAsync<InvalidOperationException>(
                () => _sut.NotifyAsync(_order, Message));

            Assert.Same(failure, thrown);
            Assert.Contains(_logger.Entries, e => e.Level == LogLevel.Error && ReferenceEquals(e.Exception, failure));
            Assert.Contains(_logger.Entries, e => e.Level == LogLevel.Error && e.Message.Contains("1001"));
        }

        [Fact]
        public async Task NotifyAsync_Cancelled_LogsInformationNotErrorAndRethrows()
        {
            using var cts = new CancellationTokenSource();
            cts.Cancel();

            await Assert.ThrowsAnyAsync<OperationCanceledException>(
                () => _sut.NotifyAsync(_order, Message, cts.Token));

            Assert.DoesNotContain(_logger.Entries, e => e.Level == LogLevel.Error);
            Assert.Contains(_logger.Entries, e => e.Message.Contains("cancelled"));
        }
    }
}
