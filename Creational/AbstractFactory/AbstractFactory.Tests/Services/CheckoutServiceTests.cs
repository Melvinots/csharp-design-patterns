using AbstractFactory.Factories;
using AbstractFactory.Interfaces;
using AbstractFactory.Models;
using AbstractFactory.Services;
using AbstractFactory.Tests.Fakes;

namespace AbstractFactory.Tests.Services;

public sealed class CheckoutServiceTests
{
    private static readonly CartItem[] Cart = [new("Keyboard", 1000m), new("Mouse", 190m)];

    // ---------- One client, every market: tax rule and price format always match

    [Fact]
    public void Philippines_TaxIsInsideThePrice_InPesos()
        => AssertReceipt(new PhilippinesMarketFactory(), "₱1,000.00", "₱190.00", "₱1,062.50", "₱127.50", "₱1,190.00");

    [Fact]
    public void Germany_TaxIsInsideThePrice_InEuros()
        => AssertReceipt(new GermanyMarketFactory(), "1.000,00 €", "190,00 €", "1.000,00 €", "190,00 €", "1.190,00 €");

    [Fact]
    public void UnitedStates_TaxIsAddedToThePrice_InDollars()
        => AssertReceipt(new UnitedStatesMarketFactory(), "$1,000.00", "$190.00", "$1,190.00", "$98.18", "$1,288.18");

    [Fact]
    public void MarketThatOnlyExistsInTests_WorksWithoutChangingCheckout()
        => AssertReceipt(new FakeMarketFactory(), "<1000>", "<190>", "<1190>", "<5>", "<1195>");

    // ---------- Input rules

    [Fact]
    public void CreateReceipt_RejectsNullAndEmptyCart()
    {
        var checkout = new CheckoutService(new FakeMarketFactory());

        Assert.Throws<ArgumentNullException>(() => checkout.CreateReceipt(null!));
        Assert.Throws<ArgumentException>(() => checkout.CreateReceipt([]));
    }

    [Fact]
    public void Checkout_RejectsNullFactory()
    {
        Assert.Throws<ArgumentNullException>(() => new CheckoutService(null!));
    }

    private static void AssertReceipt(
        IMarketFactory factory, string keyboard, string mouse, string net, string tax, string total)
    {
        Assert.Equal(
            [
                new ReceiptLine("Keyboard", keyboard),
                new ReceiptLine("Mouse", mouse),
                new ReceiptLine("Net", net),
                new ReceiptLine("Tax", tax),
                new ReceiptLine("Total to pay", total)
            ],
            new CheckoutService(factory).CreateReceipt(Cart));
    }
}
