using Proxy.Interfaces;
using Proxy.Models;

namespace Proxy.Services;

/// <summary>
/// Builds the protected proxy for a document. Register it as Scoped: it holds the
/// current user, so a Singleton would leak one user's identity into another request.
/// </summary>
public sealed class DocumentProvider : IDocumentProvider
{
    private readonly IDocumentCatalog _catalog;
    private readonly IDocumentStorage _storage;
    private readonly IAccessPolicy _accessPolicy;
    private readonly IAuditLog _auditLog;
    private readonly CurrentUser _user;
    private readonly TimeProvider _timeProvider;

    public DocumentProvider(
        IDocumentCatalog catalog,
        IDocumentStorage storage,
        IAccessPolicy accessPolicy,
        IAuditLog auditLog,
        CurrentUser user,
        TimeProvider timeProvider)
    {
        _catalog = catalog;
        _storage = storage;
        _accessPolicy = accessPolicy;
        _auditLog = auditLog;
        _user = user;
        _timeProvider = timeProvider;
    }

    public async Task<IDocument?> GetAsync(int id, CancellationToken ct = default)
    {
        var info = await _catalog.FindAsync(id, ct);

        if (info is null)
        {
            return null;
        }

        var realDocument = new RemoteDocument(info.Id, info.Title, _storage);

        return new DocumentProxy(
            realDocument,
            _accessPolicy,
            _auditLog,
            _user,
            _timeProvider);
    }
}
