namespace Proxy.Interfaces;

/// <summary>Decides whether the current user may open a document's content.</summary>
public interface IAccessPolicy
{
    bool CanAccess(int documentId);
}
