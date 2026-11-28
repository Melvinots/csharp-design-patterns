using FactoryMethod.Enums;
using FactoryMethod.Factory;
using FactoryMethod.Interfaces;
using Moq;

namespace FactoryMethod.Tests;

public class PaymentFactoryTests
{
    [Theory]
    [InlineData(PaymentMethod.Card)]
    [InlineData(PaymentMethod.GCash)]
    [InlineData(PaymentMethod.CashOnDelivery)]
    public void Create_WhenMethodIsRegistered_ReturnsMatchingPayment(
        PaymentMethod method)
    {
        // Arrange
        var cardMock = CreatePaymentMock(PaymentMethod.Card);
        var gcashMock = CreatePaymentMock(PaymentMethod.GCash);
        var codMock = CreatePaymentMock(PaymentMethod.CashOnDelivery);

        var factory = new PaymentFactory(
            new IPayment[]
            {
                cardMock.Object,
                gcashMock.Object,
                codMock.Object
            });

        // Act
        var payment = factory.Create(method);

        // Assert
        Assert.Equal(method, payment.Method);

        Assert.Same(
            method switch
            {
                PaymentMethod.Card => cardMock.Object,
                PaymentMethod.GCash => gcashMock.Object,
                PaymentMethod.CashOnDelivery => codMock.Object,
                _ => throw new ArgumentOutOfRangeException(nameof(method))
            },
            payment);
    }

    [Fact]
    public void Create_WhenMethodIsUnregistered_ThrowsArgumentException()
    {
        // Arrange
        var factory = new PaymentFactory(Array.Empty<IPayment>());

        // Act & Assert
        Assert.Throws<ArgumentException>(
            () => factory.Create((PaymentMethod)99));
    }

    private static Mock<IPayment> CreatePaymentMock(PaymentMethod method)
    {
        var paymentMock = new Mock<IPayment>();

        paymentMock
            .SetupGet(p => p.Method)
            .Returns(method);

        return paymentMock;
    }
}