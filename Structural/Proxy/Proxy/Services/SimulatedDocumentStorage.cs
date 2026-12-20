using Proxy.Interfaces;

namespace Proxy.Services;

/// <summary>SIMULATED remote storage: a 2-second delay stands in for a slow download.</summary>
public sealed class SimulatedDocumentStorage : IDocumentStorage
{
    public async Task<string> DownloadAsync(int documentId, CancellationToken ct = default)
    {
        Console.WriteLine($"[Storage] Downloading document {documentId}...");

        // SIMULATED remote network delay.
        await Task.Delay(TimeSpan.FromSeconds(2), ct);

        Console.WriteLine($"[Storage] Document {documentId} downloaded.");

        return $"Content of document {documentId}";
    }
}
