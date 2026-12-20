namespace Proxy.Models;

public sealed record DocumentAccessAttempt(
    int DocumentId,
    string UserName,
    bool IsAllowed,
    DateTimeOffset Timestamp);
