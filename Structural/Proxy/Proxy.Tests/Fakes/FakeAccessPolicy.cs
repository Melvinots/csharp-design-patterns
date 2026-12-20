using Proxy.Interfaces;

namespace Proxy.Tests.Fakes;

public sealed class FakeAccessPolicy : IAccessPolicy
{
    private readonly Lock _gate = new();
    private readonly List<int> _checkedIds = [];

    public bool IsAllowed { get; set; } = true;

    /// <summary>Every document id the policy was asked about, in call order.</summary>
    public IReadOnlyList<int> CheckedDocumentIds
    {
        get { lock (_gate) { return _checkedIds.ToArray(); } }
    }

    public bool CanAccess(int documentId)
    {
        lock (_gate) { _checkedIds.Add(documentId); }
        return IsAllowed;
    }
}
