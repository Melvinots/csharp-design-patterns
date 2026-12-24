namespace Interpreter.Rules;

/// <summary>The Context: the facts that a rule is checked against.</summary>
/// <param name="Country">Two letters, such as PH.</param>
public sealed record Cart(decimal Total, string Country);
