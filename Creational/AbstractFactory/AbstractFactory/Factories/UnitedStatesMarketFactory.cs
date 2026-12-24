using AbstractFactory.Formatting;
using AbstractFactory.Interfaces;
using AbstractFactory.Taxes;

namespace AbstractFactory.Factories;

/// <summary>A Concrete Factory: sales tax added on top of the price, amounts in dollars.</summary>
public sealed class UnitedStatesMarketFactory : IMarketFactory
{
    // SIMPLIFIED: real sales tax depends on the customer's address. This demo uses one rate.
    public ITaxPolicy CreateTaxPolicy() => new SalesTaxPolicy(rate: 0.0825m);

    public IPriceFormatter CreatePriceFormatter() => new DollarFormatter();
}
