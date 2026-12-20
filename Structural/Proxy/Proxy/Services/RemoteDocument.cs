using Proxy.Interfaces;

namespace Proxy.Services;

/// <summary>
/// The Real Subject. It does the expensive download and knows nothing about
/// roles, auditing or laziness: that is the proxy's job (single responsibility).
/// </summary>
public sealed class RemoteDocument : IDocument
{
    private readonly IDocumentStorage _storage;

    public int Id { get; }

    public string Title { get; }

    public RemoteDocument(int id, string title, IDocumentStorage storage)
    {
        Id = id;
        Title = title;
        _storage = storage;
    }

    public Task<string> GetContentAsync(CancellationToken ct = default)
        => _storage.DownloadAsync(Id, ct);
}
