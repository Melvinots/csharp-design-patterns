using Proxy.Interfaces;

namespace Proxy.Tests.Fakes;

public sealed class FakeDocumentStorage : IDocumentStorage
{
    private readonly Lock _gate = new();
    private readonly List<int> _requestedIds = [];
    private int _downloadCount;

    public int DownloadCount => Volatile.Read(ref _downloadCount);

    /// <summary>Every document id that was downloaded, in call order.</summary>
    public IReadOnlyList<int> RequestedIds
    {
        get { lock (_gate) { return _requestedIds.ToArray(); } }
    }

    /// <summary>Optional hook to control timing or failures of a download.</summary>
    public Func<int, Task<string>>? OnDownloadAsync { get; set; }

    /// <summary>The task returned by the latest download: lets tests wait for it deterministically.</summary>
    public Task<string>? LastDownload { get; private set; }

    public Task<string> DownloadAsync(int documentId, CancellationToken ct = default)
    {
        lock (_gate) { _requestedIds.Add(documentId); }
        Interlocked.Increment(ref _downloadCount);

        var download = DownloadCoreAsync(documentId);
        LastDownload = download;
        return download;
    }

    private async Task<string> DownloadCoreAsync(int documentId)
    {
        if (OnDownloadAsync is not null)
        {
            return await OnDownloadAsync(documentId);
        }

        return $"Content of document {documentId}";
    }
}
