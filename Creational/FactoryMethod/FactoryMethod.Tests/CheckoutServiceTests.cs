using FactoryMethod.Enums;
using FactoryMethod.Factory;
using FactoryMethod.Interfaces;
using FactoryMethod.Models;
using FactoryMethod.Payments;
using FactoryMethod.Services;
using Moq;

namespace FactoryMethod.Tests;

public class CheckoutServiceTests
{
    private static (CheckoutService Service, Mock<IPayment> PaymentMock) Build(PaymentResult result)
    {
        var paymentMock = new Mock<IPayment>();

        paymentMock
            .Setup(p => p.PayAsync(
                It.IsAny<Order>(),
                It.IsAny<CancellationToken>()))
            .ReturnsAsync(result);

        var factoryMock = new Mock<IPaymentFactory>();

        factoryMock
            .Setup(f => f.Create(It.IsAny<PaymentMethod>()))
            .Returns(paymentMock.Object);

        var service = new CheckoutService(factoryMock.Object);

        return (service, paymentMock);
    }

    [Fact]
    public async Task PayAsync_WhenPaymentFails_ReturnsFailedResultAndMarksOrderFailed()
    {
        // Arrange
        var expectedResult = new PaymentResult(false, PaymentProviderStatus.Failed, "Fake payment failed");

        var (service, paymentMock) = Build(expectedResult);
        var order = new Order { Status = OrderStatus.Pending };

        // Act
        var result = await service.PayAsync(order, PaymentMethod.Card);

        // Assert
        paymentMock.Verify(p => p.PayAsync(order, It.IsAny<CancellationToken>()), Times.Once);

        Assert.False(result.IsSuccess);
        Assert.Equal(PaymentProviderStatus.Failed, result.Status);
        Assert.Equal("Fake payment failed", result.ErrorMessage);
        Assert.Equal(OrderStatus.PaymentFailed, order.Status);
    }

    [Fact]
    public async Task PayAsync_WhenPaymentSucceeds_ReturnsSuccessAndMarksOrderPaid()
    {
        // Arrange
        var expectedResult = new PaymentResult(true, PaymentProviderStatus.Success, null);

        var (service, paymentMock) = Build(expectedResult);
        var order = new Order { Status = OrderStatus.Pending };

        // Act
        var result = await service.PayAsync(order, PaymentMethod.Card);

        // Assert
        paymentMock.Verify(p => p.PayAsync(order, It.IsAny<CancellationToken>()), Times.Once);

        Assert.True(result.IsSuccess);
        Assert.Null(result.ErrorMessage);
        Assert.Equal(OrderStatus.Paid, order.Status);
    }

    [Fact]
    public async Task PayAsync_WhenPaymentIsDeferred_MarksOrderPendingPayment()
    {
        // Arrange
        var expectedResult = new PaymentResult(
            true,
            PaymentProviderStatus.Success,
            null,
            IsDeferred: true);

        var (service, paymentMock) = Build(expectedResult);
        var order = new Order { Status = OrderStatus.Pending };

        // Act
        await service.PayAsync(order, PaymentMethod.Card);

        // Assert
        paymentMock.Verify(p => p.PayAsync(order, It.IsAny<CancellationToken>()), Times.Once);

        Assert.Equal(OrderStatus.PendingPayment, order.Status);
    }
}