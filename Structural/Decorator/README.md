# Decorator Pattern

> A C# / .NET example of adding logging, retry and de-duplication to an SMS notifier by wrapping it in small objects that share its interface, instead of piling flags and subclasses onto one class.

## 1. Intent

Attach additional responsibilities to an object dynamically by wrapping it in another object that has the same interface. Decorators are a flexible alternative to subclassing for extending behavior.

> **Note:** This project builds the stack by hand and through the DI container. In .NET you will also meet the same idea as `HttpClient` message handlers, stream wrappers (`BufferedStream` around `FileStream`), and resilience pipelines. See [Alternatives](#8-alternatives).

## 2. Problem

Customers receive an SMS when their order changes. The SMS provider is occasionally unavailable, a double send is annoying, and operations want a log of what happened. The tempting first solutions both go wrong.

**Flags inside one class:**

```csharp
public async Task NotifyAsync(Order order, string message)
{
    if (_enableLogging) { ... }
    if (_enableDeduplication && AlreadySent(order, message)) return;
    while (true)
    {
        try { await _gateway.SendAsync(...); break; }
        catch (ProviderDown) when (_enableRetry && ++attempts < 3) { ... }
    }
}
```

**A subclass per combination:**

```csharp
class RetryingSmsNotifier : SmsNotifier { }
class LoggingSmsNotifier : SmsNotifier { }
class LoggingRetryingSmsNotifier : SmsNotifier { }   // ...and so on
```

- One class does several jobs, so every change risks the others.
- Each flag doubles the number of behaviors to test: three flags are eight combinations.
- With subclasses, *n* features need up to 2ⁿ classes, and C# has single inheritance.
- The **order** of behaviors (does retry sit inside or outside logging?) is buried in one method.
- The choice is made at compile time or construction time, so the same notifier cannot behave differently for different callers.

## 3. Real-World Scenario

An online store sends order notifications by SMS. A notification must be **retried** when the provider is temporarily down, but never when the request itself is invalid. The same notification must not be sent twice within ten minutes, even if two parts of the application ask for it. Every notification should be **logged** with its duration, without writing customers' phone numbers or message text into the logs.

## 4. Implementation

**One interface, shared by every layer.** The real sender and every decorator implement it, so callers cannot tell how many layers they are talking to:

```csharp
public interface INotifier
{
    Task NotifyAsync(Order order, string message, CancellationToken ct = default);
}
```

**The real work.** `SmsNotifier` validates and sends. It knows nothing about logging, retry or de-duplication:

```csharp
public sealed class SmsNotifier(ISmsGateway gateway) : INotifier
{
    public async Task NotifyAsync(Order order, string message, CancellationToken ct = default)
    {
        // blank phone or message => NotificationException (a bad request, never retried)
        await gateway.SendAsync(order.PhoneNumber, message, ct);
    }
}
```

**The decorators.** Each wraps another `INotifier`, adds one behavior, and delegates:

```csharp
public sealed class RetryNotifier : INotifier
{
    public async Task NotifyAsync(Order order, string message, CancellationToken ct = default)
    {
        for (var attempt = 1; ; attempt++)
        {
            try { await _inner.NotifyAsync(order, message, ct); return; }
            catch (NotificationUnavailableException) when (attempt < _maxAttempts)
            {
                await _delay.DelayAsync(_baseDelay * attempt, ct);   // 200 ms, 400 ms, ...
            }
        }
    }
}
```

`LoggingNotifier` writes start, success (with duration) or failure, then rethrows unchanged. `DeduplicatingNotifier` skips a send if the same `(order id, message)` was **successfully** sent in the last 10 minutes.

**The composition.** The order is a deliberate decision, so it lives in one place:

```csharp
// Outermost first: Logging -> Retry -> Deduplicating -> SMS
services.AddSingleton<INotifier>(sp =>
{
    INotifier notifier = sp.GetRequiredService<SmsNotifier>();
    notifier = new DeduplicatingNotifier(notifier, sp.GetRequiredService<TimeProvider>(), sp.GetRequiredService<ILogger<DeduplicatingNotifier>>());
    notifier = new RetryNotifier(notifier, sp.GetRequiredService<INotificationDelay>());
    return new LoggingNotifier(notifier, sp.GetRequiredService<ILogger<LoggingNotifier>>());
});
```

```csharp
builder.Services.AddSingleton<ISmsGateway, ConsoleSmsGateway>();
builder.Services.AddSingleton(TimeProvider.System);
builder.Services.AddNotifications();   // registers the pipeline above
```

**The client.** It sees only `INotifier`:

```csharp
await notifier.NotifyAsync(order, "Your order has been confirmed!");
```

### Project Structure

```text
Decorator/
├── Decorator/                          # console app
│   ├── Decorators/      LoggingNotifier, RetryNotifier, DeduplicatingNotifier
│   ├── Exceptions/      NotificationException, NotificationUnavailableException
│   ├── Extensions/      NotificationServiceCollectionExtensions (the composition)
│   ├── Infrastructure/  NotificationDelay
│   ├── Interfaces/      INotifier, ISmsGateway, INotificationDelay
│   ├── Models/          Order
│   ├── Services/        SmsNotifier, ConsoleSmsGateway (SIMULATED provider)
│   └── Program.cs
├── Decorator.Tests/                    # xUnit tests
│   ├── Fakes/           FakeNotifier, FakeSmsGateway, FakeNotificationDelay, FakeTimeProvider, FakeLogger
│   └── *Tests.cs
└── README.md
```

### Running

```bash
dotnet run --project Structural/Decorator/Decorator
dotnet test Structural/Decorator/Decorator.Tests
```

The demo waits for **Enter** at the end. The simulated SMS provider fails its first attempt, so the first notification is retried. Both duplicates are skipped, also the one from another consumer, because everyone shares the same notifier.

Times and durations vary. The console logger writes in the background, so the position of the `info:` lines differs between runs. An `info:` line can appear later than the work it describes (as in the last section below), or even under the next heading. Expected output:

<details>
<summary>Expected output (click to expand)</summary>

```text
╔════════════════════════════════════════════════════╗
║  Decorator Pattern: Notification Enhancement Demo  ║
╚════════════════════════════════════════════════════╝

▶ First notification (the provider fails once, then succeeds)
────────────────────────────────────────
<time> info: Decorator.Decorators.LoggingNotifier[0] Sending notification for Order 1001
SMS provider attempt: 1
SMS provider attempt: 2
SMS sent to +639171234567: Your order has been confirmed!
<time> info: Decorator.Decorators.LoggingNotifier[0] Notification succeeded for Order 1001. Duration: <duration> ms
▶ Duplicate notification
────────────────────────────────────────
<time> info: Decorator.Decorators.LoggingNotifier[0] Sending notification for Order 1001
<time> info: Decorator.Decorators.DeduplicatingNotifier[0] Duplicate notification skipped for Order 1001
<time> info: Decorator.Decorators.LoggingNotifier[0] Notification succeeded for Order 1001. Duration: <duration> ms
▶ Duplicate requested by a different consumer
────────────────────────────────────────
<time> info: Decorator.Decorators.LoggingNotifier[0] Sending notification for Order 1001
<time> info: Decorator.Decorators.DeduplicatingNotifier[0] Duplicate notification skipped for Order 1001
<time> info: Decorator.Decorators.LoggingNotifier[0] Notification succeeded for Order 1001. Duration: <duration> ms
▶ Different notification
────────────────────────────────────────
SMS provider attempt: 3
SMS sent to +639171234567: Your order is ready for shipping!
<time> info: Decorator.Decorators.LoggingNotifier[0] Sending notification for Order 1001
<time> info: Decorator.Decorators.LoggingNotifier[0] Notification succeeded for Order 1001. Duration: <duration> ms

Press Enter to exit...
```

</details>

## 5. How It Works

```mermaid
classDiagram
    class INotifier {
        <<interface>>
        +NotifyAsync(order, message, ct) Task
    }
    class SmsNotifier {
        +NotifyAsync(order, message, ct) Task
    }
    class LoggingNotifier {
        -INotifier inner
        +NotifyAsync(order, message, ct) Task
    }
    class RetryNotifier {
        -INotifier inner
        +NotifyAsync(order, message, ct) Task
    }
    class DeduplicatingNotifier {
        -INotifier inner
        +NotifyAsync(order, message, ct) Task
    }
    class ISmsGateway {
        <<interface>>
        +SendAsync(phone, message, ct) Task
    }

    INotifier <|.. SmsNotifier
    INotifier <|.. LoggingNotifier
    INotifier <|.. RetryNotifier
    INotifier <|.. DeduplicatingNotifier
    LoggingNotifier o-- INotifier : wraps
    RetryNotifier o-- INotifier : wraps
    DeduplicatingNotifier o-- INotifier : wraps
    SmsNotifier --> ISmsGateway : sends through
```

| Participant | Responsibility |
|---|---|
| `INotifier` (component) | The interface everything implements. |
| `SmsNotifier` (concrete component) | The real work: validate and send. |
| `LoggingNotifier`, `RetryNotifier`, `DeduplicatingNotifier` (decorators) | One added behavior each, then delegate to the wrapped `INotifier`. |
| `NotificationServiceCollectionExtensions` | Assembles the stack, decides the order, and registers it as a singleton. |
| Client (`Program.cs`) | Depends only on `INotifier`. |

**Flow of one call**

```text
Client
  └─► LoggingNotifier        logs "Sending...", starts a timer
        └─► RetryNotifier    attempt 1
              └─► DeduplicatingNotifier   already sent in the last 10 minutes? if so, return
                    └─► SmsNotifier       validates, calls the gateway
```

1. The client calls `NotifyAsync` on the outermost layer.
2. Each layer does its own part, then calls the layer inside it.
3. If the provider reports a temporary failure, the exception travels outward to `RetryNotifier`, which waits and tries again from that point down.
4. On success, `DeduplicatingNotifier` records the notification, and the result travels back out through `LoggingNotifier`, which logs the outcome.

**Why this order (outermost first): Logging, Retry, Deduplicating, SMS**

- **Logging outermost:** one log entry per request, not one per attempt.
- **Retry outside Deduplicating:** every attempt re-checks "already sent?". If a duplicate request succeeds while this one is waiting to retry, the retry skips instead of sending twice.
- **Deduplicating next to the sender:** a notification is recorded only after the provider accepted it, so a failed send can be tried again.

Order matters for other pairs too:

| Pair | Outside | Inside |
|---|---|---|
| Logging and Retry | Logs once per request | Logs every attempt |
| Circuit breaker and Retry | Counts one failure per request | Counts every attempt, so it trips sooner |
| Timeout and Retry | One time budget for the whole request | A fresh budget per attempt |

**Design choices worth noting**

- **Same interface everywhere.** Callers cannot tell whether they hold the bare sender or four layers of wrappers.
- **Retry only what can succeed.** `NotificationUnavailableException` is retried. `NotificationException` (an invalid request), unexpected errors and cancellation never are. Sending an SMS twice is a nuisance, but charging a card twice is a disaster, so never wrap non-idempotent operations in a retry decorator.
- **Stateful decorators must be shared.** `DeduplicatingNotifier` remembers what it sent. It is registered through a **singleton** so every consumer shares one memory. A transient registration gives each consumer its own empty memory, and the same notification goes out twice. A test guards this.
- **De-duplication is safe under concurrency.** Concurrent duplicates queue on a lock chosen by key, so only the first one sends. A fixed set of 64 locks is shared by all keys, so memory does not grow with the number of notifications.
- **Memory is bounded.** Sent notifications older than the 10-minute window are pruned at most once a minute.
- **Time and delays are injected.** `TimeProvider` and `INotificationDelay` let tests move the clock and skip waiting.
- **Cancellation is respected.** It is never retried, and it is logged as information, not as an error.
- **No personal data in logs.** Only the order id is logged, never the phone number or message text. A test enforces this.

**Testing** uses xUnit with hand-written fakes:

| Area | Scenarios covered |
|---|---|
| `LoggingNotifier` | Start and success entries with order id, phone number and message text never logged, failure logged as an error and the same exception rethrown, cancellation logged as information |
| `RetryNotifier` | No retry on success, growing delays, stops after the maximum, invalid and unexpected errors never retried, custom attempts and delay, invalid configuration rejected, already-cancelled and cancelled-while-waiting |
| `DeduplicatingNotifier` | Duplicate skipped, still skipped just before the window ends, sent again exactly at the window end, different message or order not a duplicate, failed send not recorded, concurrent duplicates send once, old entries pruned, null order |
| `SmsNotifier` | Valid request sent, blank phone or message rejected without calling the provider, provider errors not hidden |
| Composition | One shared instance, same notification from two consumers sent once, temporary failure retried and sent once, invalid request not retried, sent again after the window |

## 6. When to Use It

- You want to **add behavior** (logging, caching, retry, metrics, validation) **without modifying** the original class.
- Behaviors must be **combined** in different ways or **chosen per use**.
- Subclassing would cause a **combinatorial explosion**, or the class is `sealed` or not yours.
- The concern is **cross-cutting**: the same wrapper applies to many implementations.

Skip it when:

- The interface is **large**. Every decorator must forward every method, so use a narrower interface or a base class that forwards by default.
- The behavior is needed **in one place only**.
- You must change the object's **internals**, not just wrap its calls.
- The layers depend on each other in **complicated, conditional ways**. A real pipeline may fit better.
- Callers depend on the **concrete type** (`is` and `as` checks see the wrapper, not the original).

**Common pitfalls**

1. **Wrong order**, chosen without thinking about it.
2. **A decorator that breaks the contract**, such as swallowing exceptions or returning different semantics.
3. **Business rules in a decorator.** Decorators add cross-cutting behavior, not domain logic.
4. **Stateful decorators registered as transient**, so state is never shared.
5. **Unbounded state**, such as a de-duplication dictionary that is never pruned.
6. **Retrying non-idempotent operations** or retrying errors that cannot succeed.
7. **A decorator that changes the interface.** That is an Adapter.
8. **Deep stacks nobody can follow.** Three or four layers are fine. Ten is a smell.

## 7. Pros and Cons

**Pros**

- **Single responsibility:** each decorator does one thing and is tested alone.
- **Open/closed:** add behavior without editing the original class.
- **Combinable and reorderable** at composition time, even per use.
- **No class explosion** compared with subclassing.
- **Testable:** each layer is tested against a fake inner `INotifier`.

**Cons**

- Many small classes, and a call goes through several objects.
- The order matters and is easy to get wrong.
- Every decorator must implement the whole interface, which gets heavy as it grows.
- Stack traces and debugging get longer.
- Stateful decorators need careful lifetime management.
- The in-memory de-duplication here is per process: it is lost on restart and not shared between application instances. A multi-instance deployment needs a shared store such as Redis or a database constraint.

## 8. Alternatives

| Approach | Difference |
|---|---|
| Flags inside one class | Simple at first, then every feature multiplies the behaviors in one method. |
| Subclass per combination | Compile-time only, and 2ⁿ classes for *n* features. |
| **Decorator** (this project) | Wrap with the same interface and stack at composition time. |
| Adapter | Wraps with a **different** interface to make something fit. |
| Proxy | Same interface too, but its purpose is to **control access** (lazy loading, security, remote calls). |
| Chain of Responsibility | Handlers decide whether to pass a request on. A decorator always delegates. |
| Middleware or `HttpClient` handlers | The same idea as a built-in pipeline for HTTP. |
| Resilience libraries (Polly, `Microsoft.Extensions.Resilience`) | Production-grade retry, circuit breaker and timeout. Prefer them over hand-written retry in real systems. |
| Scrutor's `Decorate<>` | Registers decorators in DI without hand-written factories. Adds a dependency. |

> **Adapter changes the interface. Decorator and Proxy keep it. Facade simplifies it.**

## 9. Key Takeaways

- Use a decorator to add behavior without changing a class and without a flag or subclass explosion.
- Every layer has the **same interface** as the thing it wraps.
- **Choose the order on purpose** and write down why.
- Retry only failures that can succeed, and only operations that are safe to repeat.
- Decorators that remember things must be **shared** (singleton) and their memory **bounded**.
- Keep personal data out of logs.
- Keep interfaces narrow, or decorators become expensive to maintain.
- In production, reach for a resilience library, and use hand-written decorators for the behavior that is specific to your domain.

## References

- *Design Patterns: Elements of Reusable Object-Oriented Software*, Gamma, Helm, Johnson, Vlissides
- [Refactoring.Guru: Decorator](https://refactoring.guru/design-patterns/decorator)
- [Microsoft Learn: Resilience in .NET](https://learn.microsoft.com/en-us/dotnet/core/resilience/)
- [Microsoft Learn: TimeProvider overview](https://learn.microsoft.com/en-us/dotnet/standard/datetime/timeprovider-overview)
- [Microsoft Learn: Dependency injection, service lifetimes](https://learn.microsoft.com/en-us/dotnet/core/extensions/dependency-injection)
