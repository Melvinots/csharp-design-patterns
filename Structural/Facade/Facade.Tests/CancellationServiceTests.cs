using Facade.Enums;
using Facade.Exceptions;
using Facade.Models;
using Facade.Services;
using Facade.Tests.Fakes;
using Microsoft.Extensions.Logging;

namespace Facade.Tests
{
    public class CancellationServiceTests
    {
        private const string Reason = "Customer request";

        private readonly List<string> _calls = [];
        private readonly FakeOrderRepository _orders;
        private readonly FakeShippingService _shipping;
        private readonly FakePaymentGateway _payments;
        private readonly FakeInventoryService _inventory = new();
        private readonly FakeLoyaltyService _loyalty = new();
        private readonly FakeNotifier _notifier = new();
        private readonly FakeLogger<CancellationService> _logger = new();
        private readonly CancellationService _sut;

        public CancellationServiceTests()
        {
            _orders = new FakeOrderRepository(_calls);
            _shipping = new FakeShippingService(_calls);
            _payments = new FakePaymentGateway(_calls);

            _sut = new CancellationService(_orders, _shipping, _payments, _inventory, _loyalty, _notifier, _logger);
        }

        private static Order PaidOrder() => new()
        {
            Id = 1,
            CustomerId = "CUST-001",
            Status = OrderStatus.Paid,
            ChargeId = "CHARGE-001",
            TrackingNumber = "TRACK-001",
            LoyaltyPoints = 100,
            Lines = [new OrderLine { Sku = "SKU-001", Quantity = 2 }, new OrderLine { Sku = "SKU-002", Quantity = 1 }]
        };

        private void AssertNothingTouched()
        {
            Assert.Empty(_shipping.CancelledShipments);
            Assert.Empty(_payments.Refunds);
            Assert.Equal(0, _orders.SaveAttempts);
            Assert.Equal(0, _inventory.Calls);
            Assert.Equal(0, _loyalty.Calls);
            Assert.Equal(0, _notifier.Calls);
        }

        // ---------- the happy path ----------

        [Fact]
        public async Task CancelOrderAsync_PaidOrderWithShipment_CancelsEverythingWithTheRightValues()
        {
            _orders.Add(PaidOrder());

            var result = await _sut.CancelOrderAsync(1, Reason, CancellationToken.None);

            Assert.Equal(CancellationStatus.Success, result.Status);
            Assert.Equal(new[] { "TRACK-001" }, _shipping.CancelledShipments);
            Assert.Equal(new[] { "CHARGE-001" }, _payments.Refunds);
            Assert.Equal(OrderStatus.Cancelled, _orders.Stored(1)!.Status);
            Assert.Equal(new[] { ("SKU-001", 2), ("SKU-002", 1) }, _inventory.Restocked);
            Assert.Equal(new[] { ("CUST-001", 100) }, _loyalty.Revoked);

            var (customerId, message) = Assert.Single(_notifier.Notifications);
            Assert.Equal("CUST-001", customerId);
            Assert.Contains("#1", message);
            Assert.Contains(Reason, message);
        }

        [Fact]
        public async Task CancelOrderAsync_PaidOrder_CancelsTheShipmentBeforeRefundingAndSavesLast()
        {
            _orders.Add(PaidOrder());

            await _sut.CancelOrderAsync(1, Reason, CancellationToken.None);

            Assert.Equal(new[] { "shipping:cancel", "payment:refund", "orders:save" }, _calls);
        }

        [Fact]
        public async Task CancelOrderAsync_PendingOrderWithNoShipmentOrCharge_SkipsThoseStepsAndSucceeds()
        {
            _orders.Add(new Order
            {
                Id = 2,
                CustomerId = "CUST-002",
                Status = OrderStatus.Pending,
                Lines = [new OrderLine { Sku = "SKU-009", Quantity = 1 }]
            });

            var result = await _sut.CancelOrderAsync(2, Reason, CancellationToken.None);

            Assert.Equal(CancellationStatus.Success, result.Status);
            Assert.Empty(_shipping.CancelledShipments);
            Assert.Empty(_payments.Refunds);
            Assert.Equal(OrderStatus.Cancelled, _orders.Stored(2)!.Status);
        }

        // ---------- orders that cannot or need not be cancelled ----------

        [Fact]
        public async Task CancelOrderAsync_UnknownOrder_ReturnsNotFoundAndTouchesNothing()
        {
            var result = await _sut.CancelOrderAsync(999, Reason, CancellationToken.None);

            Assert.Equal(CancellationStatus.NotFound, result.Status);
            AssertNothingTouched();
        }

        [Fact]
        public async Task CancelOrderAsync_AlreadyCancelled_ReturnsAlreadyCancelledAndTouchesNothing()
        {
            var order = PaidOrder();
            order.Status = OrderStatus.Cancelled;
            _orders.Add(order);

            var result = await _sut.CancelOrderAsync(1, Reason, CancellationToken.None);

            Assert.Equal(CancellationStatus.AlreadyCancelled, result.Status);
            AssertNothingTouched();
        }

        [Theory]
        [InlineData(OrderStatus.Shipped)]
        [InlineData(OrderStatus.Delivered)]
        public async Task CancelOrderAsync_ShippedOrDelivered_ReturnsNotCancellableAndTouchesNothing(OrderStatus status)
        {
            var order = PaidOrder();
            order.Status = status;
            _orders.Add(order);

            var result = await _sut.CancelOrderAsync(1, Reason, CancellationToken.None);

            Assert.Equal(CancellationStatus.NotCancellable, result.Status);
            AssertNothingTouched();
        }

        [Fact]
        public async Task CancelOrderAsync_CalledTwice_RefundsOnlyOnce()
        {
            _orders.Add(PaidOrder());

            var first = await _sut.CancelOrderAsync(1, Reason, CancellationToken.None);
            var second = await _sut.CancelOrderAsync(1, Reason, CancellationToken.None);

            Assert.Equal(CancellationStatus.Success, first.Status);
            Assert.Equal(CancellationStatus.AlreadyCancelled, second.Status);
            Assert.Single(_payments.Refunds);
        }

        // ---------- the steps that can fail ----------

        [Fact]
        public async Task CancelOrderAsync_ParcelAlreadyLeft_ReturnsAResultAndLeavesTheOrderUntouched()
        {
            _orders.Add(PaidOrder());
            _shipping.ExceptionToThrow = new ShipmentCannotBeCancelledException("The parcel has left.");

            var result = await _sut.CancelOrderAsync(1, Reason, CancellationToken.None);

            Assert.Equal(CancellationStatus.ShipmentCannotBeCancelled, result.Status);
            Assert.Empty(_payments.Refunds);
            Assert.Equal(0, _orders.SaveAttempts);
            Assert.Equal(OrderStatus.Paid, _orders.Stored(1)!.Status);
            Assert.Equal(0, _notifier.Calls);
        }

        [Fact]
        public async Task CancelOrderAsync_CarrierIsDown_ThrowsAndNeitherRefundsNorSaves()
        {
            _orders.Add(PaidOrder());
            _shipping.ExceptionToThrow = new HttpRequestException("carrier unreachable");

            await Assert.ThrowsAsync<HttpRequestException>(
                () => _sut.CancelOrderAsync(1, Reason, CancellationToken.None));

            Assert.Empty(_payments.Refunds);
            Assert.Equal(0, _orders.SaveAttempts);
        }

        [Fact]
        public async Task CancelOrderAsync_RefundFails_ThrowsAndTheOrderIsNotMarkedCancelled()
        {
            _orders.Add(PaidOrder());
            _payments.ExceptionToThrow = new InvalidOperationException("gateway error");

            await Assert.ThrowsAsync<InvalidOperationException>(
                () => _sut.CancelOrderAsync(1, Reason, CancellationToken.None));

            Assert.Equal(0, _orders.SaveAttempts);
            Assert.Equal(OrderStatus.Paid, _orders.Stored(1)!.Status);
            Assert.Equal(0, _inventory.Calls);
            Assert.Equal(0, _notifier.Calls);
        }

        [Fact]
        public async Task CancelOrderAsync_SaveFailsAfterTheRefund_LogsCriticalAndThrows()
        {
            _orders.Add(PaidOrder());
            var failure = new IOException("db down");
            _orders.ExceptionOnSave = failure;

            var thrown = await Assert.ThrowsAsync<IOException>(
                () => _sut.CancelOrderAsync(1, Reason, CancellationToken.None));

            Assert.Same(failure, thrown);
            Assert.Single(_payments.Refunds);
            Assert.Contains(_logger.Entries, e =>
                e.Level == LogLevel.Critical && e.Message.Contains("refunded") && ReferenceEquals(e.Exception, failure));
            Assert.Equal(0, _inventory.Calls);
            Assert.Equal(0, _notifier.Calls);
        }

        [Fact]
        public async Task CancelOrderAsync_RetriedAfterASaveFailure_CompletesAndReusesTheSameChargeId()
        {
            _orders.Add(PaidOrder());
            _orders.ExceptionOnSave = new IOException("db down");

            await Assert.ThrowsAsync<IOException>(
                () => _sut.CancelOrderAsync(1, Reason, CancellationToken.None));

            _orders.ExceptionOnSave = null;   // the database is back
            var retry = await _sut.CancelOrderAsync(1, Reason, CancellationToken.None);

            Assert.Equal(CancellationStatus.Success, retry.Status);
            Assert.Equal(OrderStatus.Cancelled, _orders.Stored(1)!.Status);

            // The gateway receives the same charge id both times, so an idempotent gateway refunds once.
            Assert.Equal(2, _payments.Refunds.Count);
            Assert.Single(_payments.Refunds.Distinct());
        }

        [Fact]
        public async Task CancelOrderAsync_PaidOrderWithNoChargeId_ThrowsBeforeTouchingAnything()
        {
            var order = PaidOrder();
            order.ChargeId = null;
            _orders.Add(order);

            await Assert.ThrowsAsync<InvalidOperationException>(
                () => _sut.CancelOrderAsync(1, Reason, CancellationToken.None));

            AssertNothingTouched();
            Assert.Equal(OrderStatus.Paid, _orders.Stored(1)!.Status);
            Assert.Contains(_logger.Entries, e => e.Level == LogLevel.Critical);
        }

        // ---------- best-effort steps ----------

        [Theory]
        [InlineData("inventory")]
        [InlineData("loyalty")]
        [InlineData("notifier")]
        public async Task CancelOrderAsync_BestEffortStepFails_StillSucceedsRunsTheOthersAndLogsTheError(string failing)
        {
            _orders.Add(PaidOrder());
            var failure = new InvalidOperationException($"{failing} failed");

            switch (failing)
            {
                case "inventory": _inventory.ExceptionToThrow = failure; break;
                case "loyalty": _loyalty.ExceptionToThrow = failure; break;
                default: _notifier.ExceptionToThrow = failure; break;
            }

            var result = await _sut.CancelOrderAsync(1, Reason, CancellationToken.None);

            Assert.Equal(CancellationStatus.Success, result.Status);
            Assert.Equal(OrderStatus.Cancelled, _orders.Stored(1)!.Status);
            Assert.Equal(1, _inventory.Calls);
            Assert.Equal(1, _loyalty.Calls);
            Assert.Equal(1, _notifier.Calls);
            Assert.Contains(_logger.Entries, e => e.Level == LogLevel.Error && ReferenceEquals(e.Exception, failure));
        }

        // ---------- input and cancellation ----------

        [Theory]
        [InlineData(null)]
        [InlineData("")]
        [InlineData("   ")]
        public async Task CancelOrderAsync_BlankReason_ThrowsAndTouchesNothing(string? reason)
        {
            _orders.Add(PaidOrder());

            await Assert.ThrowsAnyAsync<ArgumentException>(
                () => _sut.CancelOrderAsync(1, reason!, CancellationToken.None));

            AssertNothingTouched();
        }

        [Fact]
        public async Task CancelOrderAsync_AlreadyCancelledRequest_ThrowsAndTouchesNothing()
        {
            _orders.Add(PaidOrder());
            using var cts = new CancellationTokenSource();
            cts.Cancel();

            await Assert.ThrowsAnyAsync<OperationCanceledException>(
                () => _sut.CancelOrderAsync(1, Reason, cts.Token));

            AssertNothingTouched();
        }

        [Fact]
        public async Task CancelOrderAsync_CancelledDuringTheRefund_ThrowsAndDoesNotSave()
        {
            _orders.Add(PaidOrder());
            _payments.ExceptionToThrow = new OperationCanceledException();

            await Assert.ThrowsAnyAsync<OperationCanceledException>(
                () => _sut.CancelOrderAsync(1, Reason, CancellationToken.None));

            Assert.Equal(0, _orders.SaveAttempts);
            Assert.Equal(OrderStatus.Paid, _orders.Stored(1)!.Status);
        }
    }
}
