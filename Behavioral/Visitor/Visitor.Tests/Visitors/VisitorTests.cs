using Visitor.Items;
using Visitor.Tests.Fakes;
using Visitor.Visitors;

namespace Visitor.Tests.Visitors;

public sealed class VisitorTests
{
    private static readonly ICartItem Grinder = new PhysicalProduct("Coffee Grinder", 1200m, 1.5m);
    private static readonly ICartItem Course = new DigitalProduct("Video Course", 800m);
    private static readonly ICartItem GiftCard = new GiftCard(500m);

    [Fact]
    public void Tax_DependsOnTheKindOfItem()
    {
        var tax = new TaxCalculator();

        Assert.Equal(144m, Grinder.Accept(tax)); // 12 %
        Assert.Equal(40m, Course.Accept(tax));   // 5 %
        Assert.Equal(0m, GiftCard.Accept(tax));
    }

    [Fact]
    public void Tax_IsRoundedToCents_HalfUp()
    {
        // 5 % of 0.50 is 0.025
        Assert.Equal(0.03m, new DigitalProduct("Sticker", 0.50m).Accept(new TaxCalculator()));
    }

    [Fact]
    public void Weight_CountsPhysicalProductsOnly()
    {
        var weight = new ShippingWeight();

        Assert.Equal(1.5m, Grinder.Accept(weight));
        Assert.Equal(0m, Course.Accept(weight));
        Assert.Equal(0m, GiftCard.Accept(weight));
    }

    [Fact]
    public void CustomsForm_ListsPhysicalProductsOnly()
    {
        var customs = new CustomsForm();

        Assert.Equal("Coffee Grinder, 1.50 kg, value 1200.00", Grinder.Accept(customs));
        Assert.Null(Course.Accept(customs));
        Assert.Null(GiftCard.Accept(customs));
    }

    [Fact]
    public void CustomsForm_IsTheSame_WhateverTheServerCulture()
    {
        using var culture = CultureScope.CommaDecimal();

        Assert.Equal("Coffee Grinder, 1.50 kg, value 1200.00", Grinder.Accept(new CustomsForm()));
    }
}
