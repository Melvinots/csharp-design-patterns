using Proxy.Interfaces;
using Proxy.Models;

namespace Proxy.Services;

/// <summary>Demo audit log. A real one would write to durable, append-only storage.</summary>
public sealed class ConsoleAuditLog : IAuditLog
{
    public void Record(DocumentAccessAttempt attempt)
    {
        var result = attempt.IsAllowed ? "ALLOWED" : "DENIED";

        Console.WriteLine(
            $"[Audit] {attempt.UserName} | " +
            $"Document: {attempt.DocumentId} | " +
            $"Access: {result} | " +
            $"Time: {attempt.Timestamp:O}");
    }
}
