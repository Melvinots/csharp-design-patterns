namespace Proxy.Interfaces;

/// <summary>
/// The only way callers obtain a document. It always returns the protected proxy,
/// so no endpoint can forget the access check or the audit line.
/// </summary>
public interface IDocumentProvider
{
    /// <returns>The document, or <c>null</c> when the id is unknown.</returns>
    Task<IDocument?> GetAsync(int id, CancellationToken ct = default);
}
