using Interpreter.Rules;
using Interpreter.Tests.Fakes;

namespace Interpreter.Tests.Rules;

/// <summary>The rule objects alone, without any text.</summary>
public sealed class RuleTests
{
    private static readonly Cart Cart = new(1000m, "PH");

    [Theory]
    [InlineData(999.99, true)]
    [InlineData(1000, false)]
    [InlineData(1000.01, false)]
    public void TotalAbove_DoesNotIncludeTheAmountItself(decimal amount, bool expected)
    {
        Assert.Equal(expected, new TotalAbove(amount).IsMetBy(Cart));
    }

    [Theory]
    [InlineData("PH", true)]
    [InlineData("ph", true)]
    [InlineData("DE", false)]
    public void CountryIs_IgnoresUpperAndLowerCase(string country, bool expected)
    {
        Assert.Equal(expected, new CountryIs(country).IsMetBy(Cart));
    }

    [Theory]
    [InlineData(true, true, true, true)]
    [InlineData(true, false, false, true)]
    [InlineData(false, true, false, true)]
    [InlineData(false, false, false, false)]
    public void CombinedRules_CombineBothAnswers(bool left, bool right, bool expectedBoth, bool expectedEither)
    {
        Assert.Equal(expectedBoth, new BothRules(new FakeRule(left), new FakeRule(right)).IsMetBy(Cart));
        Assert.Equal(expectedEither, new EitherRule(new FakeRule(left), new FakeRule(right)).IsMetBy(Cart));
    }

    [Fact]
    public void CombinedRules_PassTheCartOn()
    {
        var left = new FakeRule(true);
        var right = new FakeRule(true);

        new BothRules(left, right).IsMetBy(Cart);

        Assert.Same(Cart, left.CheckedCart);
        Assert.Same(Cart, right.CheckedCart);
    }

    [Fact]
    public void ToString_ShowsTheGroups_WhateverTheServerCulture()
    {
        using var culture = CultureScope.CommaDecimal();

        var rule = new EitherRule(new BothRules(new TotalAbove(99.50m), new CountryIs("PH")), new TotalAbove(5000m));

        Assert.Equal("((total > 99.50 and country = PH) or total > 5000)", rule.ToString());
    }
}
