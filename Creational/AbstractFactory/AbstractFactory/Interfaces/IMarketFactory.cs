namespace AbstractFactory.Interfaces;

/// <summary>
/// The Abstract Factory: creates everything checkout needs for one market.
/// Both products come from the same factory, so they always belong together.
/// </summary>
public interface IMarketFactory
{
    ITaxPolicy CreateTaxPolicy();
    IPriceFormatter CreatePriceFormatter();
}
