using AbstractFactory.Formatting;
using AbstractFactory.Interfaces;
using AbstractFactory.Tests.Fakes;

namespace AbstractFactory.Tests.Formatting;

public sealed class PriceFormatterTests
{
    public static TheoryData<IPriceFormatter, string, string> Formats => new()
    {
        { new PesoFormatter(), "₱1,234,567.50", "₱0.00" },
        { new DollarFormatter(), "$1,234,567.50", "$0.00" },
        { new EuroFormatter(), "1.234.567,50 €", "0,00 €" }
    };

    [Theory]
    [MemberData(nameof(Formats))]
    public void Format_WritesGroupsAndTwoDecimals(IPriceFormatter formatter, string large, string zero)
    {
        Assert.Equal(large, formatter.Format(1234567.5m));
        Assert.Equal(zero, formatter.Format(0m));
    }

    [Theory]
    [MemberData(nameof(Formats))]
    public void Format_IsTheSame_WhateverTheServerCulture(IPriceFormatter formatter, string large, string zero)
    {
        using var culture = CultureScope.CommaDecimal();

        Assert.Equal(large, formatter.Format(1234567.5m));
        Assert.Equal(zero, formatter.Format(0m));
    }
}
