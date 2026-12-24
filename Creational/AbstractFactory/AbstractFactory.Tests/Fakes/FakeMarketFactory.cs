using AbstractFactory.Interfaces;
using AbstractFactory.Models;

namespace AbstractFactory.Tests.Fakes;

/// <summary>A market the production code has never heard of: a fixed tax of 5 and amounts written as &lt;1.5&gt;.</summary>
public sealed class FakeMarketFactory : IMarketFactory
{
    public ITaxPolicy CreateTaxPolicy() => new FixedTaxPolicy();

    public IPriceFormatter CreatePriceFormatter() => new BracketFormatter();

    private sealed class FixedTaxPolicy : ITaxPolicy
    {
        public TaxBreakdown Calculate(decimal cartTotal) => new(Net: cartTotal, Tax: 5m);
    }

    private sealed class BracketFormatter : IPriceFormatter
    {
        public string Format(decimal amount) => FormattableString.Invariant($"<{amount}>");
    }
}
