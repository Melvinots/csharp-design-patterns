using AbstractFactory.Formatting;
using AbstractFactory.Interfaces;
using AbstractFactory.Taxes;

namespace AbstractFactory.Factories;

/// <summary>A Concrete Factory: 12% VAT included in the price, amounts in pesos.</summary>
public sealed class PhilippinesMarketFactory : IMarketFactory
{
    public ITaxPolicy CreateTaxPolicy() => new VatIncludedTaxPolicy(rate: 0.12m);

    public IPriceFormatter CreatePriceFormatter() => new PesoFormatter();
}
