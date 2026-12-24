using AbstractFactory.Models;

namespace AbstractFactory.Interfaces;

/// <summary>An Abstract Product: works out the tax for a cart.</summary>
public interface ITaxPolicy
{
    /// <param name="cartTotal">The sum of the prices as shown in the shop.</param>
    TaxBreakdown Calculate(decimal cartTotal);
}
