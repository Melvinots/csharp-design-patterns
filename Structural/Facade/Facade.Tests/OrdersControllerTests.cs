using Facade.Controllers;
using Facade.Enums;
using Facade.Models;
using Facade.Tests.Fakes;
using Microsoft.AspNetCore.Mvc.Infrastructure;

namespace Facade.Tests
{
    public class OrdersControllerTests
    {
        private readonly FakeCancellationService _facade = new();
        private readonly OrdersController _sut;

        public OrdersControllerTests()
        {
            _sut = new OrdersController(_facade);
        }

        [Theory]
        [InlineData(CancellationStatus.Success, 200)]
        [InlineData(CancellationStatus.NotFound, 404)]
        [InlineData(CancellationStatus.AlreadyCancelled, 409)]
        [InlineData(CancellationStatus.NotCancellable, 409)]
        [InlineData(CancellationStatus.ShipmentCannotBeCancelled, 409)]
        public async Task CancelOrder_MapsEachStatusToTheRightHttpCode(CancellationStatus status, int expectedCode)
        {
            _facade.StatusToReturn = status;

            var result = await _sut.CancelOrder(1, new CancelOrderRequest("Customer request"), CancellationToken.None);

            var withCode = Assert.IsAssignableFrom<IStatusCodeActionResult>(result);
            Assert.Equal(expectedCode, withCode.StatusCode);
        }

        [Fact]
        public async Task CancelOrder_PassesTheOrderIdReasonAndTokenToTheFacade()
        {
            using var cts = new CancellationTokenSource();

            await _sut.CancelOrder(42, new CancelOrderRequest("Changed my mind"), cts.Token);

            Assert.Equal((42, "Changed my mind", cts.Token), _facade.LastCall);
        }

        [Fact]
        public async Task CancelOrder_UnmappedStatus_ThrowsInsteadOfSilentlyReturning500()
        {
            _facade.StatusToReturn = (CancellationStatus)999;

            await Assert.ThrowsAsync<ArgumentOutOfRangeException>(
                () => _sut.CancelOrder(1, new CancelOrderRequest("x"), CancellationToken.None));
        }
    }
}
