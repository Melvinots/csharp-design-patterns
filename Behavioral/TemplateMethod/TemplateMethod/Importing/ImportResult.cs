namespace TemplateMethod.Importing;

public sealed record ImportResult(int SavedCount, IReadOnlyList<RejectedRow> Rejected);

/// <param name="Number">The position in the file. The first product is 1.</param>
public sealed record RejectedRow(int Number, string Reason);
