using AbstractFactory.Interfaces;
using AbstractFactory.Models;

namespace AbstractFactory.Taxes;

/// <summary>A Concrete Product: the tax is added at checkout, so the customer pays more than the cart total.</summary>
public sealed class SalesTaxPolicy : ITaxPolicy
{
    private readonly decimal _rate;

    public SalesTaxPolicy(decimal rate)
    {
        ArgumentOutOfRangeException.ThrowIfNegative(rate);
        _rate = rate;
    }

    public TaxBreakdown Calculate(decimal cartTotal)
    {
        ArgumentOutOfRangeException.ThrowIfNegative(cartTotal);

        var tax = Math.Round(cartTotal * _rate, 2, MidpointRounding.AwayFromZero);

        return new TaxBreakdown(Net: cartTotal, Tax: tax);
    }
}
