using AbstractFactory.Taxes;

namespace AbstractFactory.Tests.Taxes;

public sealed class TaxPolicyTests
{
    [Fact]
    public void VatIncluded_CustomerPaysTheCartTotal()
    {
        var breakdown = new VatIncludedTaxPolicy(0.12m).Calculate(1120m);

        Assert.Equal(1000m, breakdown.Net);
        Assert.Equal(120m, breakdown.Tax);
        Assert.Equal(1120m, breakdown.Total);
    }

    [Fact]
    public void SalesTax_CustomerPaysTheCartTotalPlusTax()
    {
        var breakdown = new SalesTaxPolicy(0.10m).Calculate(1120m);

        Assert.Equal(1120m, breakdown.Net);
        Assert.Equal(112m, breakdown.Tax);
        Assert.Equal(1232m, breakdown.Total);
    }

    [Theory]
    [InlineData(0.01)]
    [InlineData(0.99)]
    [InlineData(19.99)]
    [InlineData(100)]
    [InlineData(1234.57)]
    public void VatIncluded_NetPlusTaxIsAlwaysExactlyThePrice(decimal cartTotal)
    {
        var breakdown = new VatIncludedTaxPolicy(0.19m).Calculate(cartTotal);

        Assert.Equal(cartTotal, breakdown.Total);
        Assert.Equal(decimal.Round(breakdown.Net, 2), breakdown.Net);
        Assert.Equal(decimal.Round(breakdown.Tax, 2), breakdown.Tax);
    }

    [Fact]
    public void HalfACent_IsRoundedUp()
    {
        // 10 x 0.0825 = 0.825. The .NET default (banker's rounding) would give 0.82.
        Assert.Equal(0.83m, new SalesTaxPolicy(0.0825m).Calculate(10m).Tax);

        // 0.25 / 2 = 0.125. The .NET default would give 0.12.
        Assert.Equal(0.13m, new VatIncludedTaxPolicy(1m).Calculate(0.25m).Net);
    }

    [Fact]
    public void FreeCart_HasNoTax()
    {
        Assert.Equal(0m, new VatIncludedTaxPolicy(0.12m).Calculate(0m).Tax);
        Assert.Equal(0m, new SalesTaxPolicy(0.10m).Calculate(0m).Tax);
    }

    [Fact]
    public void NegativeAmountsAndRates_AreRejected()
    {
        Assert.Throws<ArgumentOutOfRangeException>(() => new VatIncludedTaxPolicy(-0.01m));
        Assert.Throws<ArgumentOutOfRangeException>(() => new SalesTaxPolicy(-0.01m));
        Assert.Throws<ArgumentOutOfRangeException>(() => new VatIncludedTaxPolicy(0.12m).Calculate(-1m));
        Assert.Throws<ArgumentOutOfRangeException>(() => new SalesTaxPolicy(0.10m).Calculate(-1m));
    }
}
