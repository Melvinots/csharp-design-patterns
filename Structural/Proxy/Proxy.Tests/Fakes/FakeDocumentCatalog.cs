using Proxy.Interfaces;
using Proxy.Models;

namespace Proxy.Tests.Fakes;

public sealed class FakeDocumentCatalog : IDocumentCatalog
{
    private readonly DocumentInfo[] _documents;

    public FakeDocumentCatalog(params DocumentInfo[] documents)
        => _documents = documents;

    public Task<IReadOnlyList<DocumentInfo>> ListAsync(CancellationToken ct = default)
        => Task.FromResult<IReadOnlyList<DocumentInfo>>(_documents);

    public Task<DocumentInfo?> FindAsync(int id, CancellationToken ct = default)
        => Task.FromResult(_documents.FirstOrDefault(d => d.Id == id));
}
