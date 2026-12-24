using System.Globalization;

namespace Interpreter.Rules;

/// <summary>A Terminal Expression: "total > 1000". It contains no other rules.</summary>
public sealed record TotalAbove(decimal Amount) : IRule
{
    public bool IsMetBy(Cart cart) => cart.Total > Amount;

    public override string ToString() => string.Create(CultureInfo.InvariantCulture, $"total > {Amount}");
}
