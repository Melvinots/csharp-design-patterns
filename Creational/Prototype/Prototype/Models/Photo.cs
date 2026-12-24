namespace Prototype.Models;

/// <summary>Immutable, so an original and its copies can safely share the same photo.</summary>
public sealed record Photo(string Url, string AltText);
