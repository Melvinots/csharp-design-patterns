namespace TemplateMethod.Importing;

/// <summary>One product as the supplier sent it, not checked yet. Price is null if it is missing or unreadable.</summary>
public sealed record ProductRow(string Sku, string Name, decimal? Price);
