namespace Proxy.Interfaces;

/// <summary>
/// The Subject: the interface shared by the real document and its proxy.
/// Callers only know this type, so they cannot tell (and must not care) which one they hold.
/// </summary>
public interface IDocument
{
    int Id { get; }

    string Title { get; }

    /// <summary>The expensive part: the full document content.</summary>
    Task<string> GetContentAsync(CancellationToken ct = default);
}
