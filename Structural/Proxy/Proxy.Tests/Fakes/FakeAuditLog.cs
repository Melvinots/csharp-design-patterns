using Proxy.Interfaces;
using Proxy.Models;

namespace Proxy.Tests.Fakes;

public sealed class FakeAuditLog : IAuditLog
{
    private readonly Lock _gate = new();
    private readonly List<DocumentAccessAttempt> _attempts = [];

    public IReadOnlyList<DocumentAccessAttempt> Attempts
    {
        get { lock (_gate) { return _attempts.ToArray(); } }
    }

    public void Record(DocumentAccessAttempt attempt)
    {
        lock (_gate) { _attempts.Add(attempt); }
    }
}
