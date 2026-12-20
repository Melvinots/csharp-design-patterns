using Proxy.Interfaces;
using Proxy.Models;

namespace Proxy.Services;

/// <summary>SIMULATED catalog: a real one would query a database for id and title only.</summary>
public sealed class SimulatedDocumentCatalog : IDocumentCatalog
{
    private static readonly DocumentInfo[] Documents =
    [
        new(101, "Financial Report"),
        new(102, "Payroll Summary"),
        new(103, "Quarterly Forecast"),
    ];

    public Task<IReadOnlyList<DocumentInfo>> ListAsync(CancellationToken ct = default)
        => Task.FromResult<IReadOnlyList<DocumentInfo>>(Documents);

    public Task<DocumentInfo?> FindAsync(int id, CancellationToken ct = default)
        => Task.FromResult(Documents.FirstOrDefault(d => d.Id == id));
}
