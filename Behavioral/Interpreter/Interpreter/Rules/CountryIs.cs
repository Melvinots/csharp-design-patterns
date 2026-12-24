namespace Interpreter.Rules;

/// <summary>A Terminal Expression: "country = PH".</summary>
public sealed record CountryIs(string Country) : IRule
{
    public bool IsMetBy(Cart cart) => string.Equals(cart.Country, Country, StringComparison.OrdinalIgnoreCase);

    public override string ToString() => $"country = {Country}";
}
