using Proxy.Interfaces;
using Proxy.Models;

namespace Proxy.Services;

/// <summary>
/// Only the Finance role may open document content. The comparison is deliberately
/// case-sensitive: an authorization check should fail closed.
/// </summary>
public sealed class FinanceAccessPolicy : IAccessPolicy
{
    public const string RequiredRole = "Finance";

    private readonly CurrentUser _user;

    public FinanceAccessPolicy(CurrentUser user)
    {
        _user = user;
    }

    public bool CanAccess(int documentId)
        => _user.Role == RequiredRole;
}
