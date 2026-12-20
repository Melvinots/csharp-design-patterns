namespace Proxy.Interfaces;

/// <summary>Remote store that holds the (large) document content.</summary>
public interface IDocumentStorage
{
    Task<string> DownloadAsync(int documentId, CancellationToken ct = default);
}
