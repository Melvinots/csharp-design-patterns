using AbstractFactory.Formatting;
using AbstractFactory.Interfaces;
using AbstractFactory.Taxes;

namespace AbstractFactory.Factories;

/// <summary>A Concrete Factory: 19% VAT included in the price, amounts in euros.</summary>
public sealed class GermanyMarketFactory : IMarketFactory
{
    public ITaxPolicy CreateTaxPolicy() => new VatIncludedTaxPolicy(rate: 0.19m);

    public IPriceFormatter CreatePriceFormatter() => new EuroFormatter();
}
