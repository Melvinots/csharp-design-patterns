namespace Interpreter.Rules;

/// <summary>A Nonterminal Expression: "left or right".</summary>
public sealed record EitherRule(IRule Left, IRule Right) : IRule
{
    public bool IsMetBy(Cart cart) => Left.IsMetBy(cart) || Right.IsMetBy(cart);

    public override string ToString() => $"({Left} or {Right})";
}
