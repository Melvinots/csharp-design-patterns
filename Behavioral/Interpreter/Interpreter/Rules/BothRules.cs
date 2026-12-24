namespace Interpreter.Rules;

/// <summary>A Nonterminal Expression: "left and right". Each side can be a single rule or a whole tree.</summary>
public sealed record BothRules(IRule Left, IRule Right) : IRule
{
    public bool IsMetBy(Cart cart) => Left.IsMetBy(cart) && Right.IsMetBy(cart);

    public override string ToString() => $"({Left} and {Right})";
}
