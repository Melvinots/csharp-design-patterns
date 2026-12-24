using Interpreter.Rules;

namespace Interpreter.Tests.Fakes;

/// <summary>A rule with a fixed answer.</summary>
public sealed class FakeRule(bool answer) : IRule
{
    public Cart? CheckedCart { get; private set; }

    public bool IsMetBy(Cart cart)
    {
        CheckedCart = cart;
        return answer;
    }
}
