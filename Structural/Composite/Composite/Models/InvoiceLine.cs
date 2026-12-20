namespace Composite.Models;

public sealed record InvoiceLine(int Depth, string Name, decimal Amount);
