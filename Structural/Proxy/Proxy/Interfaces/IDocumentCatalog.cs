using Proxy.Models;

namespace Proxy.Interfaces;

/// <summary>
/// Cheap metadata (id + title) for the list page. Never touches document content,
/// so showing 200 documents costs 200 titles, not 200 downloads.
/// </summary>
public interface IDocumentCatalog
{
    Task<IReadOnlyList<DocumentInfo>> ListAsync(CancellationToken ct = default);

    Task<DocumentInfo?> FindAsync(int id, CancellationToken ct = default);
}
