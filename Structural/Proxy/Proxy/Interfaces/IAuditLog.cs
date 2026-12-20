using Proxy.Models;

namespace Proxy.Interfaces;

/// <summary>Records every attempt to open a document, allowed or denied.</summary>
public interface IAuditLog
{
    void Record(DocumentAccessAttempt attempt);
}
