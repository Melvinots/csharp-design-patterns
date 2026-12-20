using Proxy.Interfaces;
using Proxy.Models;

namespace Proxy.Services;

/// <summary>
/// The Proxy. Same interface as the real document, but it decides WHETHER and WHEN
/// the real content is loaded:
/// <list type="bullet">
/// <item><b>Protection</b>: the access policy is checked on every call.</item>
/// <item><b>Audit</b>: every attempt is recorded, allowed or denied.</item>
/// <item><b>Virtual (lazy)</b>: content is downloaded on first use only, and at most once.</item>
/// </list>
/// Order matters: check, then audit, then load. A denied call never reaches the real document.
/// </summary>
public sealed class DocumentProxy : IDocument
{
    private readonly IDocument _realDocument;
    private readonly IAccessPolicy _accessPolicy;
    private readonly IAuditLog _auditLog;
    private readonly CurrentUser _user;
    private readonly TimeProvider _timeProvider;

    private readonly Lock _gate = new();
    private Task<string>? _contentTask;

    // Cheap members are forwarded without any check: titles are not protected, content is.
    public int Id => _realDocument.Id;

    public string Title => _realDocument.Title;

    public DocumentProxy(
        IDocument realDocument,
        IAccessPolicy accessPolicy,
        IAuditLog auditLog,
        CurrentUser user,
        TimeProvider timeProvider)
    {
        ArgumentNullException.ThrowIfNull(realDocument);
        ArgumentNullException.ThrowIfNull(accessPolicy);
        ArgumentNullException.ThrowIfNull(auditLog);
        ArgumentNullException.ThrowIfNull(user);
        ArgumentNullException.ThrowIfNull(timeProvider);

        _realDocument = realDocument;
        _accessPolicy = accessPolicy;
        _auditLog = auditLog;
        _user = user;
        _timeProvider = timeProvider;
    }

    public async Task<string> GetContentAsync(CancellationToken ct = default)
    {
        // 0. A caller that already gave up must not start a download nobody will wait for.
        ct.ThrowIfCancellationRequested();

        // 1. Authorize on EVERY call, not only the first: access revoked after the
        //    content was cached must still be denied.
        var isAllowed = _accessPolicy.CanAccess(Id);

        // 2. Audit every attempt, including the denied ones.
        _auditLog.Record(new DocumentAccessAttempt(
            Id,
            _user.Name,
            isAllowed,
            _timeProvider.GetUtcNow()));

        // 3. Denied: never touch the real document. The message carries no user data.
        if (!isAllowed)
        {
            throw new UnauthorizedAccessException(
                $"Access to document {Id} was denied.");
        }

        // 4. Get or start the single shared download.
        //    It uses CancellationToken.None on purpose: it is shared, so no single
        //    caller's token may cancel it for everyone else.
        Task<string> contentTask;

        lock (_gate)
        {
            // A load that already failed (for example after its last waiter left) must not
            // be handed to a new caller: start a fresh attempt instead.
            if (_contentTask is { IsFaulted: true } or { IsCanceled: true })
            {
                _contentTask = null;
            }

            _contentTask ??= _realDocument.GetContentAsync(CancellationToken.None);
            contentTask = _contentTask;
        }

        // 5. Each caller can cancel its own WAIT without affecting the shared load.
        //    A failed load needs no cleanup here: the next call drops it (see step 4).
        return await contentTask.WaitAsync(ct);
    }
}
