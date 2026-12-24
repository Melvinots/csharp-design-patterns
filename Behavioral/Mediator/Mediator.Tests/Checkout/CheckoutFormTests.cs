using Mediator.Checkout;
using Mediator.Tests.Fakes;

namespace Mediator.Tests.Checkout;

public sealed class CheckoutFormTests
{
    private readonly CheckoutForm _form = new(subtotal: 1000m);

    [Fact]
    public void NewForm_OffersCountriesOnly()
    {
        Assert.Equal(["Philippines", "Germany"], _form.Country.Options);
        Assert.Empty(_form.Shipping.Options);
        Assert.Equal("1000.00 + shipping", _form.TotalText);
        Assert.False(_form.PlaceOrder.IsEnabled);
        Assert.Null(_form.Order);
    }

    // ---------- Country > shipping > total

    [Fact]
    public void Country_DecidesTheShippingOptions()
    {
        _form.Country.Select("Philippines");
        Assert.Equal(["Standard", "Express"], _form.Shipping.Options);
        Assert.Equal("1000.00 + shipping", _form.TotalText);

        _form.Country.Select("Germany");
        Assert.Equal(["Standard"], _form.Shipping.Options);
    }

    [Fact]
    public void Shipping_ChangesTheTotal()
    {
        _form.Country.Select("Philippines");

        _form.Shipping.Select("Express");
        Assert.Equal("1250.00", _form.TotalText);

        _form.Shipping.Select("Standard");
        Assert.Equal("1100.00", _form.TotalText);
    }

    [Fact]
    public void NewCountry_WithTheSameOption_KeepsItButChangesTheFee()
    {
        FillIn("Philippines", "Standard");

        _form.Country.Select("Germany");

        Assert.Equal("Standard", _form.Shipping.Selected);
        Assert.Equal("1500.00", _form.TotalText);
        Assert.True(_form.PlaceOrder.IsEnabled);
    }

    [Fact]
    public void NewCountry_WithoutTheSelectedOption_ResetsShippingTotalAndButton()
    {
        FillIn("Philippines", "Express");

        _form.Country.Select("Germany");

        Assert.Null(_form.Shipping.Selected);
        Assert.Equal("1000.00 + shipping", _form.TotalText);
        Assert.False(_form.PlaceOrder.IsEnabled);
    }

    // ---------- The button

    [Fact]
    public void Button_NeedsShippingAndTerms_InAnyOrder()
    {
        _form.AcceptTerms.Toggle();
        Assert.False(_form.PlaceOrder.IsEnabled);

        _form.Country.Select("Germany");
        Assert.False(_form.PlaceOrder.IsEnabled);

        _form.Shipping.Select("Standard");
        Assert.True(_form.PlaceOrder.IsEnabled);

        _form.AcceptTerms.Toggle();
        Assert.False(_form.PlaceOrder.IsEnabled);
    }

    [Fact]
    public void Click_PlacesTheOrder_OnlyOnce()
    {
        FillIn("Philippines", "Express");

        _form.PlaceOrder.Click();

        Assert.Equal(new PlacedOrder("Philippines", "Express", 1250m), _form.Order);
        Assert.False(_form.PlaceOrder.IsEnabled);
        Assert.Throws<InvalidOperationException>(_form.PlaceOrder.Click);
    }

    // ---------- Other rules

    [Fact]
    public void TotalText_IsTheSame_WhateverTheServerCulture()
    {
        using var culture = CultureScope.CommaDecimal();

        _form.Country.Select("Germany");
        _form.Shipping.Select("Standard");

        Assert.Equal("1500.00", _form.TotalText);
    }

    [Theory]
    [InlineData(0)]
    [InlineData(-1)]
    public void Subtotal_MustBePositive(decimal subtotal)
    {
        Assert.Throws<ArgumentOutOfRangeException>(() => new CheckoutForm(subtotal));
    }

    private void FillIn(string country, string shipping)
    {
        _form.Country.Select(country);
        _form.Shipping.Select(shipping);
        _form.AcceptTerms.Toggle();
        Assert.True(_form.PlaceOrder.IsEnabled);
    }
}
