using Interpreter.Parsing;
using Interpreter.Rules;
using Interpreter.Tests.Fakes;

namespace Interpreter.Tests.Parsing;

/// <summary>The rules are records, so two trees with the same content are equal.</summary>
public sealed class RuleParserTests
{
    private static readonly IRule Above10 = new TotalAbove(10m);
    private static readonly IRule Above20 = new TotalAbove(20m);
    private static readonly IRule InPh = new CountryIs("PH");

    // ---------- Valid rules

    [Fact]
    public void SingleComparisons()
    {
        Assert.Equal(Above10, RuleParser.Parse("total > 10"));
        Assert.Equal(InPh, RuleParser.Parse("country = PH"));
    }

    [Fact]
    public void AndOr_JoinTwoRules()
    {
        Assert.Equal(new BothRules(Above10, InPh), RuleParser.Parse("total > 10 and country = PH"));
        Assert.Equal(new EitherRule(Above10, InPh), RuleParser.Parse("total > 10 or country = PH"));
    }

    [Fact]
    public void And_IsStrongerThanOr_OnBothSides()
    {
        Assert.Equal(
            new EitherRule(Above20, new BothRules(Above10, InPh)),
            RuleParser.Parse("total > 20 or total > 10 and country = PH"));

        Assert.Equal(
            new EitherRule(new BothRules(Above10, InPh), Above20),
            RuleParser.Parse("total > 10 and country = PH or total > 20"));
    }

    [Theory]
    [InlineData("and")]
    [InlineData("or")]
    public void LongChains_AreReadFromLeftToRight(string word)
    {
        IRule Join(IRule left, IRule right) => word == "and" ? new BothRules(left, right) : new EitherRule(left, right);

        Assert.Equal(
            Join(Join(Above10, InPh), Above20),
            RuleParser.Parse($"total > 10 {word} country = PH {word} total > 20"));
    }

    [Fact]
    public void CaseAndExtraSpaces_DoNotMatter()
    {
        Assert.Equal(new BothRules(Above10, InPh), RuleParser.Parse("  TOTAL >  10\tAnd Country = ph "));
    }

    [Fact]
    public void Amounts_UseAPoint_WhateverTheServerCulture()
    {
        using var culture = CultureScope.CommaDecimal();

        Assert.Equal(new TotalAbove(99.5m), RuleParser.Parse("total > 99.50"));
        Assert.Throws<FormatException>(() => RuleParser.Parse("total > 99,50"));
    }

    // ---------- Mistakes

    [Theory]
    [InlineData("", "Word 1: expected 'total' or 'country', but found the end.")]
    [InlineData("weight > 5", "Word 1: expected 'total' or 'country', but found 'weight'.")]
    [InlineData("total = 5", "Word 2: expected '>', but found '='.")]
    [InlineData("total > lots", "Word 3: expected an amount such as 1000 or 99.50, but found 'lots'.")]
    [InlineData("total > -5", "Word 3: expected an amount such as 1000 or 99.50, but found '-5'.")]
    [InlineData("country > PH", "Word 2: expected '=', but found '>'.")]
    [InlineData("country = PHL", "Word 3: expected a country of two letters, but found 'PHL'.")]
    [InlineData("country = P1", "Word 3: expected a country of two letters, but found 'P1'.")]
    [InlineData("country =", "Word 3: expected a country of two letters, but found the end.")]
    [InlineData("total > 5 and", "Word 5: expected 'total' or 'country', but found the end.")]
    [InlineData("total > 5 country = PH", "Word 4: expected 'and', 'or' or the end of the rule, but found 'country'.")]
    public void Mistake_SaysWhereAndWhatIsExpected(string text, string expectedMessage)
    {
        var exception = Assert.Throws<FormatException>(() => RuleParser.Parse(text));

        Assert.Equal(expectedMessage, exception.Message);
    }

    [Fact]
    public void NullText_IsRejected()
    {
        Assert.Throws<ArgumentNullException>(() => RuleParser.Parse(null!));
    }

    // ---------- Text and rules together

    [Theory]
    [InlineData(1500, "PH", true)]
    [InlineData(1500, "DE", false)]
    [InlineData(6000, "DE", true)]
    [InlineData(500, "PH", false)]
    public void ParsedRule_ChecksCarts(decimal total, string country, bool expected)
    {
        var rule = RuleParser.Parse("total > 5000 or total > 1000 and country = PH");

        Assert.Equal(expected, rule.IsMetBy(new Cart(total, country)));
    }
}
