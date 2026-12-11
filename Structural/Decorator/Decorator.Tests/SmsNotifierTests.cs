using Decorator.Exceptions;
using Decorator.Models;
using Decorator.Services;
using Decorator.Tests.Fakes;

namespace Decorator.Tests
{
    public class SmsNotifierTests
    {
        private readonly FakeSmsGateway _gateway = new();
        private readonly SmsNotifier _sut;

        public SmsNotifierTests()
        {
            _sut = new SmsNotifier(_gateway);
        }

        [Fact]
        public async Task NotifyAsync_ValidRequest_SendsToTheGateway()
        {
            await _sut.NotifyAsync(new Order { Id = 1, PhoneNumber = "+639171234567" }, "Order confirmed");

            Assert.Equal(("+639171234567", "Order confirmed"), Assert.Single(_gateway.Sent));
        }

        [Theory]
        [InlineData("")]
        [InlineData("   ")]
        public async Task NotifyAsync_BlankPhoneNumber_ThrowsNotificationExceptionAndSendsNothing(string phone)
        {
            await Assert.ThrowsAsync<NotificationException>(
                () => _sut.NotifyAsync(new Order { Id = 1, PhoneNumber = phone }, "Order confirmed"));

            Assert.Equal(0, _gateway.Attempts);
        }

        [Theory]
        [InlineData("")]
        [InlineData("   ")]
        public async Task NotifyAsync_BlankMessage_ThrowsNotificationExceptionAndSendsNothing(string message)
        {
            await Assert.ThrowsAsync<NotificationException>(
                () => _sut.NotifyAsync(new Order { Id = 1, PhoneNumber = "+639171234567" }, message));

            Assert.Equal(0, _gateway.Attempts);
        }

        [Fact]
        public async Task NotifyAsync_NullOrder_Throws()
        {
            await Assert.ThrowsAsync<ArgumentNullException>(() => _sut.NotifyAsync(null!, "Order confirmed"));
        }

        [Fact]
        public async Task NotifyAsync_GatewayFails_ThePhoneProviderErrorIsNotHidden()
        {
            var failure = new NotificationUnavailableException("Provider down.");
            _gateway.ExceptionToThrow = _ => failure;

            var thrown = await Assert.ThrowsAsync<NotificationUnavailableException>(
                () => _sut.NotifyAsync(new Order { Id = 1, PhoneNumber = "+639171234567" }, "Order confirmed"));

            Assert.Same(failure, thrown);
        }
    }
}
