# Proxy Pattern

> A C# / .NET example of putting a stand-in in front of an expensive, confidential document: it has the same interface as the real one, but decides whether the caller may read it, when it is downloaded, and that every attempt is recorded.

## 1. Intent

Provide a stand-in for another object that has the **same interface** and **controls access** to it: it may refuse the call, delay it, share its result, or record it.

> **Note:** This project uses one combined proxy, `DocumentProxy`, that is **protection** (access check), **audit** (every attempt recorded) and **virtual / lazy** (content loaded on first use, at most once) in front of an `IDocument`. It *wraps* the real document by composition (it does not subclass it). Caching, remote and logging proxies are listed under [Alternatives](#8-alternatives).

## 2. Problem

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

## 3. Real-World Scenario

An e-commerce back office holds confidential finance documents. Requirements:

1. Listing documents must be cheap (titles only).
2. Opening a document needs the **Finance** role, and **every** attempt, allowed or denied, is audited.
3. The content is downloaded only when someone is allowed to read it, and **once**, even if many callers ask at the same time.
4. A failed download must not break the document forever.
5. The rules must be testable with fakes: no network, no real user.

## 4. Implementation

**The subject.** The interface shared by the real document and its proxy. Clients only ever see this type, so they cannot tell which one they hold:

```csharp
public interface IDocument
{
    int Id { get; }
    string Title { get; }
    Task<string> GetContentAsync(CancellationToken ct = default);   // the expensive part
}
```

**The real subject.** `RemoteDocument` downloads the content through `IDocumentStorage`. It knows nothing about roles, auditing or laziness.

**The proxy.** `DocumentProxy` implements the same interface and wraps an `IDocument`. The order matters: check, then audit, then load.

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

**Getting a document.** `DocumentProvider` is the only way callers obtain a document, and it always returns the proxy, never the raw `RemoteDocument`. It is registered as **Scoped** because it holds the current user (a Singleton would leak one user's identity into another request):

```csharp
builder.Services.AddSingleton(TimeProvider.System);
builder.Services.AddScoped(_ => currentUser);          // in ASP.NET Core: built from HttpContext.User
builder.Services.AddScoped<IDocumentProvider, DocumentProvider>();
builder.Services.AddScoped<IDocumentCatalog, SimulatedDocumentCatalog>();
builder.Services.AddScoped<IDocumentStorage, SimulatedDocumentStorage>();
builder.Services.AddScoped<IAccessPolicy, FinanceAccessPolicy>();
builder.Services.AddScoped<IAuditLog, ConsoleAuditLog>();
```

**The client.** It knows nothing about roles, auditing or downloads:

```csharp
var document = await provider.GetAsync(101);          // titles only, nothing downloaded yet
var content  = await document!.GetContentAsync();     // checked, audited, downloaded once
```

**In ASP.NET Core** (a sketch, not compiled in this repo). Controllers only ever see `IDocument`, and `Export` and `EmailReport` call the same `GetAsync`, so the rule lives in **one** place:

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

In a real app, `CurrentUser` (or the policy) is built from `HttpContext.User`, and `[Authorize]` stays on the endpoint as the first line of defence.

### Project Structure

```text
Proxy/
├── Proxy/                             # console app
│   ├── Interfaces/  IDocument, IDocumentStorage, IAccessPolicy, IAuditLog, IDocumentCatalog, IDocumentProvider
│   ├── Models/      CurrentUser, DocumentAccessAttempt, DocumentInfo
│   ├── Services/    DocumentProxy, RemoteDocument, DocumentProvider, FinanceAccessPolicy, ConsoleAuditLog,
│   │                SimulatedDocumentStorage, SimulatedDocumentCatalog
│   └── Program.cs
├── Proxy.Tests/                       # xUnit tests, hand-written fakes (no mocking library)
│   ├── Fakes/       FakeDocumentStorage, FakeAccessPolicy, FakeAuditLog, FakeDocumentCatalog
│   └── DocumentProxyTests, DocumentProviderTests, FinanceAccessPolicyTests
└── README.md
```

The `Simulated...` classes stand in for a database and a remote storage service. `Proxy` references the repository's `Shared` project (for `DemoConsole`), so it builds inside the repository, not on its own.

### Running

```bash
dotnet run --project Structural/Proxy/Proxy
dotnet test Structural/Proxy/Proxy.Tests
```

The demo waits for **Enter** at the end and takes about 3 seconds before that prompt. Each scenario runs in its own DI scope, like one web request. The user for that request is set before the scope is created (in ASP.NET Core it would come from `HttpContext.User`):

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

## 5. How It Works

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

| Participant | Responsibility |
|---|---|
| `IDocument` (subject) | The interface shared by the real document and the proxy. The only type clients see. |
| `RemoteDocument` (real subject) | Does the actual, expensive work: downloads the content. No rules. |
| `DocumentProxy` (proxy) | Same interface. Checks access, audits, and loads the real content lazily and once. |
| `IAccessPolicy`, `IAuditLog` | The rule and the record the proxy uses. Injected, so tests can fake them. |
| `DocumentProvider` | Makes sure clients only ever get proxies. Scoped, because it holds the current user. |
| Client (`Program.cs`, controllers) | Asks the provider for a document and reads it. Never sees `RemoteDocument`. |

**Flow**

1. The client asks `IDocumentProvider.GetAsync(id)`. The provider finds the title in the catalog (no download) and returns a `DocumentProxy` wrapping a `RemoteDocument`.
2. The client reads `Id` or `Title`. The proxy forwards them without any check: titles are cheap and unprotected.
3. The client calls `GetContentAsync()`. The proxy asks `IAccessPolicy.CanAccess` and records the attempt, allowed or denied.
4. If denied, the proxy throws `UnauthorizedAccessException`. The storage is never called.
5. If allowed, the proxy starts **one** shared download (or joins the one already running, or reuses the finished one) and returns the content.
6. If that download failed or was cancelled, the next call starts a fresh one instead of reusing the failure.

**Design choices worth noting**

- **The proxy wraps an `IDocument` instead of subclassing it.** It works with any real subject and is easy to fake in tests.
- **Check, then audit, then load.** The step that can say no goes first, so a denied call never reaches storage.
- **The policy is checked on every call.** Access revoked after the content was cached is still denied.
- **`Id` and `Title` are forwarded without a check.** Titles are cheap and unprotected. Only the content is guarded.
- **The shared download uses `CancellationToken.None`.** One caller's token must not cancel it for everyone. Each caller cancels only its own wait (`WaitAsync`).
- **A failed or cancelled load is dropped on entry.** One rule covers every case, including a failure that happens while nobody is waiting.
- **`TimeProvider` is injected.** Audit timestamps are deterministic in tests.
- **`DocumentProvider` is Scoped.** It holds the current user. A Singleton would leak identity between requests.
- **The denied message has no user name.** Exception messages end up in logs. The audit log is where identity belongs.
- **The role check is case-sensitive.** Authorization should fail closed.

**Testing** uses xUnit with hand-written fakes that **record every call**. 30 test cases (each `[InlineData]` row counts). Every rule below was mutation-checked: the defect was put back into the code and the matching test turned red.

| Area | Scenarios covered |
|---|---|
| Lazy loading | Reading `Id` and `Title` never downloads, checks or audits; a known id returns its title without a download |
| Protection | Denied access never downloads and is audited; access revoked after the content was cached is still denied; the denied message does not leak the user name; role rule (case-sensitive) |
| Audit | Right user, document id and clock time for allowed and denied attempts; the real document id is used even when the real document is not a `RemoteDocument` |
| Loading once | Content loads once and is reused; one download for many callers (interleaved and truly parallel) |
| Failure recovery | A failed or cancelled download is retried, even if nobody was waiting; all waiters see the same failure |
| Cancellation | One caller cancelling does not break the others or later callers; an already-cancelled caller does nothing (no audit, no download) |
| Provider | Returns a protected proxy, `null` for unknown ids, and loads the requested id |
| Construction | The constructor rejects null dependencies |

The many-threads test uses dedicated threads and a storage that blocks briefly on purpose. That is what makes it fail if the `lock` is removed, even on a single-core machine.

## 6. When to Use It

- Creating or loading the real object is **expensive** and may not be needed (virtual / lazy).
- **Access rules** must hold for every caller, in one place (protection).
- The real object is **remote** and callers should not care (remote).
- You want **caching or auditing** without touching callers (caching / logging).

Skip it when:

- Framework authorization already covers it (`[Authorize]` / policies for a plain role check).
- You only add behavior to every call and never skip or delay the real one. That is a **Decorator**.
- There is one caller and no growth. A plain `if` is clearer (YAGNI).

**Common pitfalls**

1. **A "proxy" with a different interface.** That is an Adapter.
2. **Business rules creeping into the proxy** beyond access control.
3. **A Singleton proxy holding per-user state**, which leaks data between users.
4. **Returning `null` on denial**, so callers cannot tell "forbidden" from "missing".
5. **A `Lazy<Task<T>>` that caches a failure forever.**
6. **Letting one caller's `CancellationToken` cancel a shared load.**

## 7. Pros and Cons

**Pros**

- **Callers are unchanged:** same interface.
- **Security and audit live in one place**, so no endpoint can forget them.
- **The real object stays simple** (single responsibility).
- **Each rule is testable with fakes:** no network, no real user.

**Cons**

- One more type per concern.
- A proxy that grows too many jobs needs splitting into a chain.
- Indirection makes it harder to step through in a debugger.
- Easy to over-apply where a plain `if` would do.

**Known limits**

- `IAccessPolicy.CanAccess` is **synchronous**. A policy that needs I/O would need an async version.
- If **every** caller cancels, the shared download still runs to completion (wasted work). A reference-counted `CancellationTokenSource` would fix it, at the cost of complexity.
- Content is held as one `string` per proxy (a 50 MB document is 50 MB+ in memory). Stream large documents. The proxy is per-request (Scoped), so it is released with the request.
- There is **no cache invalidation**. If you cache across requests, define how stale content is detected.
- The audit log here writes to the console. A real one needs durable, append-only storage, and a failure policy (should a failed audit write block access?).
- Authentication and the real role model are out of scope: `CurrentUser` has a single role string.

## 8. Alternatives

| Approach | Difference |
|---|---|
| **Combined proxy** (this project) | One proxy does protection, audit and lazy loading. Simple while it stays small. |
| Single-purpose proxies | Virtual, protection, remote, caching or logging proxies, one job each. Chain them when the combined one grows. |
| Decorator | Same interface, but **adds** behavior to every call (timing, retry, logging). Always calls through. |
| Adapter | **Changes** the interface to translate. |
| Facade | A **new, simpler** interface over several objects. |
| `Lazy<T>` / `Lazy<Task<T>>` | The virtual-proxy idea in one type. Lazy value and nothing else (watch failure caching). |
| `[Authorize]` / policies | The framework does a plain role check. Add a proxy only for rules every caller must obey. |
| `DispatchProxy` / interceptors | Runtime-generated proxies for a cross-cutting concern on many interfaces. Less code, harder to debug. |

> **Adapter translates. Decorator adds. Facade simplifies. Proxy guards.**

## 9. Key Takeaways

- A proxy has the **same interface** as the real object and controls access to it.
- Test: *"Can the real call be skipped or delayed on purpose?"* If yes, it is a Proxy. If it always calls through and adds behavior, it is a Decorator.
- Callers get proxies **only** through a provider, so the rule cannot be forgotten.
- Check, audit, then load. A denied call must never touch the real object.
- Shared async work needs one start, a lock, per-caller cancellation, and recovery from failure.
- Match lifetimes: anything that holds the current user is Scoped.

## References

- *Design Patterns: Elements of Reusable Object-Oriented Software*, Gamma, Helm, Johnson, Vlissides
- [Refactoring.Guru: Proxy](https://refactoring.guru/design-patterns/proxy)
- [Microsoft Learn: `Lazy<T>`](https://learn.microsoft.com/dotnet/api/system.lazy-1)
- [Microsoft Learn: `Task.WaitAsync`](https://learn.microsoft.com/dotnet/api/system.threading.tasks.task.waitasync)
- [Microsoft Learn: `DispatchProxy`](https://learn.microsoft.com/dotnet/api/system.reflection.dispatchproxy)
