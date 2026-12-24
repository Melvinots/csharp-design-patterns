namespace AbstractFactory.Models;

public sealed record TaxBreakdown(decimal Net, decimal Tax)
{
    /// <summary>What the customer pays.</summary>
    public decimal Total => Net + Tax;
}
