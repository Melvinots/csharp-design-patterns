using AbstractFactory.Interfaces;
using AbstractFactory.Models;

namespace AbstractFactory.Taxes;

/// <summary>A Concrete Product: the tax is already inside the price, so the customer pays the cart total.</summary>
public sealed class VatIncludedTaxPolicy : ITaxPolicy
{
    private readonly decimal _rate;

    public VatIncludedTaxPolicy(decimal rate)
    {
        ArgumentOutOfRangeException.ThrowIfNegative(rate);
        _rate = rate;
    }

    public TaxBreakdown Calculate(decimal cartTotal)
    {
        ArgumentOutOfRangeException.ThrowIfNegative(cartTotal);

        var net = Math.Round(cartTotal / (1 + _rate), 2, MidpointRounding.AwayFromZero);

        // Subtracting (instead of rounding the tax too) keeps net + tax exactly equal to the total.
        return new TaxBreakdown(Net: net, Tax: cartTotal - net);
    }
}
