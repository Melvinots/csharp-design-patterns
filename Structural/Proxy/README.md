# Proxy

> **Proxy guards.** Same interface as the real object, but it decides *whether*, *when* and *how* the real object is reached.

## Intent

Provide a stand-in for another object that has the **same interface** and **controls access** to it: it may refuse the call, delay it, share its result, or record it.

> [!NOTE]
> **Variant used here:** one combined proxy, `DocumentProxy`, that is **protection** (access check), **audit** (every attempt recorded) and **virtual / lazy** (content loaded on first use, at most once) in front of an `IDocument`. It *wraps* the real document by composition (it does not subclass it). Caching, remote and logging proxies are listed under [Alternatives](#alternatives).

## Problem

A `Report` class downloads its full content (about 50 MB, about 2 seconds) **inside its constructor**:

- The list page builds 200 `Report` objects just to show titles: slow and memory-hungry.
- Access rules are copy-pasted into controller actions (`if (!User.IsInRole("Finance")) return Forbid();` plus a manual audit line). One action (`Export`) forgot the check, and nobody can tell whether that was deliberate.
- The suggested fixes make it worse: constructor flags (`lazy`, `checkAccess`, `audit`) put concerns into `Report` and stay optional; subclasses (`LazyReport`, `SecureReport`, `LazySecureAuditedReport`...) grow as 2^n and cannot stop the base constructor from downloading.

| Change request | Without a proxy |
|---|---|
| Fast list page, load only the opened report | Rewrite `Report` and every caller |
| Finance only + audit **every** access | Copy the check into every action; forgetting one fails *open* |
| New `Export` / `EmailReport` endpoints | More places to forget the check |
| Content moves to a remote HTTP service | Async and failures leak into a constructor |
| Test the access rule without downloading | Impossible: the rule is tangled with `User` and the download |

## Real-World Scenario

An e-commerce back office holds confidential finance documents. Requirements:

1. Listing documents must be cheap (titles only).
2. Opening a document needs the **Finance** role, and **every** attempt, allowed or denied, is audited.
3. The content is downloaded only when someone is allowed to read it, and **once**, even if many callers ask at the same time.
4. A failed download must not break the document forever.
5. The rules must be testable with fakes: no network, no real user.

## Implementation

### Project Structure

```
Proxy/
├── Proxy/                          console demo (DI + simulated storage, output via Shared/DemoConsole)
│   ├── Interfaces/                 IDocument, IDocumentStorage, IAccessPolicy,
│   │                               IAuditLog, IDocumentCatalog, IDocumentProvider
│   ├── Models/                     CurrentUser, DocumentAccessAttempt, DocumentInfo
│   ├── Services/
│   │   ├── DocumentProxy.cs        the Proxy
│   │   ├── RemoteDocument.cs       the Real Subject
│   │   ├── DocumentProvider.cs     hands out proxies, never raw documents
│   │   ├── FinanceAccessPolicy.cs, ConsoleAuditLog.cs
│   │   └── SimulatedDocumentStorage.cs, SimulatedDocumentCatalog.cs   (SIMULATED)
│   └── Program.cs                  3 scenarios, one DI scope (request) each
├── Proxy.Tests/                    xUnit, hand-written fakes (no mocking library)
│   ├── Fakes/
│   ├── DocumentProxyTests.cs, DocumentProviderTests.cs, FinanceAccessPolicyTests.cs
└── README.md
```

### Running

From the repository root:

```bash
dotnet run  --project Structural/Proxy/Proxy
dotnet test Structural/Proxy/Proxy.Tests
```

The demo needs the repository's `Shared` project (`DemoConsole`) and waits for **Enter** at the end. It takes about 3 seconds before that prompt.

Each scenario runs in its own DI scope, like one web request. The user for that request is set before the scope is created (in ASP.NET Core it would come from `HttpContext.User`):

| # | User | Request | What to look for |
|---|---|---|---|
| 1 | Melvin (Finance) | Read document 101 **twice** | One `[Storage]` download; the second read has none, but is still audited |
| 2 | Jamie (Support) | Read document 101 | `DENIED` in the audit and **no** `[Storage]` line: the real document is never touched |
| 3 | Melvin (Finance) | Open document 999 | Provider returns `null`: "not found", not "forbidden" |

Expected output (timestamps vary; `[Audit]` and `[Storage]` lines come from the services and print uncoloured):

```text
╔══════════════════════════════════════════╗
║  Proxy Pattern: Protected Document Demo  ║
╚══════════════════════════════════════════╝

▶ Melvin (Finance): Finance user reads a report twice (one download)
────────────────────────────────────────
[Audit] Melvin | Document: 101 | Access: ALLOWED | Time: <timestamp>
[Storage] Downloading document 101...
[Storage] Document 101 downloaded.
  ✔  Read 1: Financial Report: Content of document 101
[Audit] Melvin | Document: 101 | Access: ALLOWED | Time: <timestamp>
  ✔  Read 2: Financial Report: Content of document 101

▶ Jamie (Support): Support user is denied (nothing downloaded)
────────────────────────────────────────
[Audit] Jamie | Document: 101 | Access: DENIED | Time: <timestamp>
  ✘  Access to document 101 was denied.

▶ Melvin (Finance): Document that does not exist
────────────────────────────────────────
  ✘  Document #999 not found


Press Enter to exit...
```

The demo reads from one caller at a time. Many callers at once are covered by the tests (`WhenCalledConcurrently_...`, `WhenCalledFromManyThreads_DownloadsOnlyOnce`).

### The core: `DocumentProxy`

```csharp
public async Task<string> GetContentAsync(CancellationToken ct = default)
{
    ct.ThrowIfCancellationRequested();                       // 0. caller already gave up

    var isAllowed = _accessPolicy.CanAccess(Id);             // 1. check on EVERY call
    _auditLog.Record(new DocumentAccessAttempt(              // 2. audit allowed AND denied
        Id, _user.Name, isAllowed, _timeProvider.GetUtcNow()));

    if (!isAllowed)                                          // 3. denied: real document untouched
        throw new UnauthorizedAccessException($"Access to document {Id} was denied.");

    Task<string> contentTask;
    lock (_gate)                                             // 4. one shared download
    {
        if (_contentTask is { IsFaulted: true } or { IsCanceled: true })
            _contentTask = null;                             //    never reuse a failed load
        _contentTask ??= _realDocument.GetContentAsync(CancellationToken.None);
        contentTask = _contentTask;
    }

    return await contentTask.WaitAsync(ct);                  // 5. each caller cancels only its own wait
}
```

### Using it in ASP.NET Core (sketch, not compiled in this repo)

Register the provider as **Scoped**, because it holds the current user. Controllers only ever see `IDocument`:

```csharp
[HttpGet("{id:int}")]
public async Task<IActionResult> Open(int id, CancellationToken ct)
{
    var document = await _documents.GetAsync(id, ct);   // IDocumentProvider
    if (document is null) return NotFound();

    try   { return Ok(await document.GetContentAsync(ct)); }
    catch (UnauthorizedAccessException) { return Forbid(); }
}
```

`Export` and `EmailReport` call the same `GetAsync`, so the rule lives in **one** place. In a real app, `CurrentUser` (or the policy) is built from `HttpContext.User`, and `[Authorize]` stays on the endpoint as the first line of defence.

## How It Works

```mermaid
classDiagram
    class IDocument {
        <<interface>>
        +int Id
        +string Title
        +GetContentAsync(ct) Task~string~
    }
    class RemoteDocument {
        +GetContentAsync(ct)
    }
    class DocumentProxy {
        -Task~string~ _contentTask
        +GetContentAsync(ct)
    }
    class IAccessPolicy { <<interface>> +CanAccess(id) bool }
    class IAuditLog { <<interface>> +Record(attempt) }
    class IDocumentStorage { <<interface>> +DownloadAsync(id, ct) }
    class IDocumentProvider { <<interface>> +GetAsync(id, ct) }

    IDocument <|.. RemoteDocument
    IDocument <|.. DocumentProxy
    DocumentProxy o-- IDocument : wraps the real subject
    DocumentProxy --> IAccessPolicy
    DocumentProxy --> IAuditLog
    RemoteDocument --> IDocumentStorage
    IDocumentProvider ..> DocumentProxy : builds
```

### Participants

| Participant | Role | Here |
|---|---|---|
| Subject | Interface shared by real object and proxy | `IDocument` |
| Real Subject | Does the actual (expensive) work | `RemoteDocument` |
| Proxy | Same interface, controls access to the real subject | `DocumentProxy` |
| Client | Only knows the Subject | controllers, `Program.cs` |
| Provider | Makes sure clients only get proxies | `DocumentProvider` |

### Flow

```
Controller ──► IDocumentProvider.GetAsync(id)     (titles only, nothing downloaded)
                     │
                     ▼
               DocumentProxy (IDocument)
                     │  GetContentAsync()
                     ▼
        ┌── IAccessPolicy.CanAccess? ──┐
        │ no                           │ yes
        ▼                              ▼
   audit DENIED                   audit ALLOWED
   throw Unauthorized                  │
   (storage never called)              ▼
                         shared download in flight / done? ─ yes ─► reuse it
                                       │ no (or it failed)
                                       ▼
                         IDocumentStorage.DownloadAsync (once)
```

### Design choices

| Choice | Why |
|---|---|
| Proxy **wraps** an `IDocument` instead of subclassing | Works with any real subject, easy to fake in tests |
| Check **then** audit **then** load | The step that can say no goes first; a denied call never reaches storage |
| Policy checked on **every** call | Access revoked after the content was cached is still denied |
| `Id`/`Title` forwarded without a check | Titles are cheap and unprotected; only content is guarded |
| Shared download uses `CancellationToken.None` | One caller's token must not cancel it for everyone; each caller cancels only its own wait (`WaitAsync`) |
| Failed or cancelled load is dropped **on entry** | One rule covers every case, including a failure that happens while nobody is waiting |
| `TimeProvider` injected | Deterministic audit timestamps in tests |
| `DocumentProvider` is **Scoped** | It holds the current user; a Singleton would leak identity between requests |
| Denied message has no user name | Exception messages end up in logs; the audit log is where identity belongs |
| Policy check is **case-sensitive** | Authorization should fail closed |

### Testing

30 test cases (each `[InlineData]` row counts), hand-written fakes that **record every call**. Every rule below was mutation-checked: the defect was put back into the code and the named test turned red.

| Rule | Test(s) |
|---|---|
| Lazy: reading `Id`/`Title` never downloads, checks or audits | `IdAndTitle_NeverTouchPolicyAuditOrStorage`, `GetAsync_WhenIdIsKnown_ReturnsTitleWithoutDownloading` |
| Denied access never downloads, and is audited | `WhenAccessDenied_NeverDownloads`, `GetAsync_ReturnedDocument_IsProtected` |
| Access is re-checked after the content is cached | `WhenAccessRevokedAfterLoad_StillDenies` |
| Content loads once and is reused | `WhenCalledAgain_ReusesDownloadedContent` |
| One download for many callers (interleaved and truly parallel) | `WhenCalledConcurrently_...`, `WhenCalledFromManyThreads_DownloadsOnlyOnce` |
| A failed or cancelled download is retried, even if nobody was waiting | `WhenFirstDownloadFails_...`, `WhenSharedDownloadFails_AllWaitersFail_...`, `...AfterEveryWaiterLeft_...`, `WhenDownloadItselfIsCancelled_...` |
| One caller cancelling does not break the others, or later callers | `WhenOneCallerCancels_OthersStillComplete`, `...LaterCallerJoinsSameDownload` |
| An already-cancelled caller does nothing (no audit, no download) | `WhenTokenAlreadyCancelled_DoesNothing` |
| Audit has the right user, document id and clock time | `RecordsAllowedAndDeniedAttempts`, `UsesRealDocumentId_EvenWhenRealDocumentIsNotRemoteDocument` |
| Denied message does not leak the user name | `DeniedMessage_DoesNotLeakUserName` |
| Role rule (case-sensitive) | `FinanceAccessPolicyTests` |
| Provider returns a protected proxy, `null` for unknown ids | `DocumentProviderTests` |
| Constructor rejects null dependencies | `Constructor_WithNullDependency_Throws` |

The many-threads test uses dedicated threads and a storage that blocks briefly on purpose. That is what makes it fail if the `lock` is removed, even on a single-core machine.

## When to Use It

- Creating or loading the real object is **expensive** and may not be needed (virtual / lazy).
- **Access rules** must hold for every caller, in one place (protection).
- The real object is **remote** and callers should not care (remote).
- You want **caching or auditing** without touching callers (caching / logging).

**Skip it when:**

- Framework authorization already covers it (`[Authorize]` / policies for a plain role check).
- You only add behavior to every call and never skip or delay the real one: that is a **Decorator**.
- There is one caller and no growth: a plain `if` is clearer (YAGNI).

**Common pitfalls**

- A "proxy" with a *different* interface is an Adapter.
- Business rules creeping into the proxy beyond access control.
- A Singleton proxy holding per-user state (a data leak between users).
- Returning `null` on denial, so callers cannot tell "forbidden" from "missing".
- A `Lazy<Task<T>>` that caches a failure forever.
- Letting one caller's `CancellationToken` cancel a shared load.

## Pros and Cons

| Pros | Cons |
|---|---|
| Callers unchanged: same interface | One more type per concern |
| Security and audit in **one** place | A proxy that grows too many jobs needs splitting into a chain |
| Real object stays simple (single responsibility) | Indirection: harder to step through in a debugger |
| Each rule testable with fakes | Easy to over-apply where a plain `if` would do |

### Known limits

- `IAccessPolicy.CanAccess` is **synchronous**; a policy that needs I/O would need an async version.
- If **every** caller cancels, the shared download still runs to completion (wasted work). A reference-counted `CancellationTokenSource` would fix it, at the cost of complexity.
- Content is held as one `string` per proxy (a 50 MB document is 50 MB+ in memory). Stream large documents. The proxy is per-request (Scoped), so it is released with the request.
- There is **no cache invalidation**: if you cache across requests, define how stale content is detected.
- The audit log here writes to the console. A real one needs durable, append-only storage, and a failure policy (should a failed audit write block access?).
- Authentication and the real role model are out of scope: `CurrentUser` has a single role string.

## Alternatives

| Need | Use | Difference |
|---|---|---|
| Add behavior to **every** call (timing, retry, logging) | Decorator | Always calls through; adds, does not guard |
| Translate to a different interface | Adapter | Interface changes |
| Simplify many objects behind one API | Facade | New, simpler interface over several objects |
| Lazy value, nothing else | `Lazy<T>` / `Lazy<Task<T>>` | The virtual-proxy idea in one type (watch failure caching) |
| Plain role check on an endpoint | `[Authorize]` / policies | Framework does it; add a proxy only for rules every caller must obey |
| Cross-cutting concern on many interfaces | `DispatchProxy` / interceptors | Runtime-generated proxies: less code, harder to debug |

## Key Takeaways

- **Adapter translates. Decorator adds. Facade simplifies. Proxy guards.**
- Test: *"Can the real call be skipped or delayed on purpose?"* If yes, it is a Proxy.
- Callers get proxies **only** through a provider, so the rule cannot be forgotten.
- Check, audit, then load. A denied call must never touch the real object.
- Shared async work needs: one start, a lock, per-caller cancellation, and recovery from failure.
- Match lifetimes: anything that holds the current user is Scoped.

## References

- Gamma, Helm, Johnson, Vlissides: *Design Patterns: Elements of Reusable Object-Oriented Software* (Proxy, Structural).
- [Refactoring Guru: Proxy](https://refactoring.guru/design-patterns/proxy)
- [`Lazy<T>`](https://learn.microsoft.com/dotnet/api/system.lazy-1) and [`Task.WaitAsync`](https://learn.microsoft.com/dotnet/api/system.threading.tasks.task.waitasync) (Microsoft Learn)
- [`DispatchProxy`](https://learn.microsoft.com/dotnet/api/system.reflection.dispatchproxy) (Microsoft Learn)
