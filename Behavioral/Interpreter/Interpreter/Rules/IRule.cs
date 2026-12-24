namespace Interpreter.Rules;

/// <summary>The Expression: a complete rule, or a part of one.</summary>
public interface IRule
{
    bool IsMetBy(Cart cart);
}
