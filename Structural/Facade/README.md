# Facade Pattern

> A C# / .NET example of cancelling an order across six subsystems (orders, shipping, payments, inventory, loyalty, notifications) through one front door that owns the sequence and the "what if it fails" logic.

## 1. Intent

Provide a unified, simpler interface to a set of interfaces in a subsystem. A facade defines a higher-level interface that makes the subsystem easier to use for the common job, without hiding the subsystem itself.

> **Note:** In layered .NET code the same class is often called an *application service* or *orchestrator*. "Facade" describes its shape (one simple front door), and "application service" describes its layer. This project's `CancellationService` is both.

## 2. Problem

Cancelling an order touches six subsystems, in a specific order, with different consequences when a step fails. Without a facade, every caller does this itself:

```csharp
// Controller, admin tool, mobile API, support tool... each with its own copy
var order = await _orders.GetAsync(id, ct);
if (order.Status == OrderStatus.Cancelled) return ...;
await _shipping.CancelShipmentAsync(order.TrackingNumber, ct);
await _payments.RefundAsync(order.ChargeId, ct);
order.Status = OrderStatus.Cancelled;
await _orders.SaveAsync(order, ct);
_inventory.Restock(order.Lines);       // what if this throws?
_loyalty.Revoke(order.CustomerId, order.LoyaltyPoints);
await _notifier.NotifyAsync(...);
```

- Every caller must know **which** subsystems to call, in **what order**, and **how to undo** a half-finished job.
- The copies **drift apart**: one forgets to restock, another refunds before checking the shipment, and nobody can tell which differences are deliberate.
- A failure in a *minor* step (a text message) can break or hide a *finished* cancellation.
- Testing a caller needs six fakes **and** knowledge of the call order.
- HTTP concerns (status codes) get mixed into business workflow.

## 3. Real-World Scenario

An online store lets customers and staff cancel orders. A cancellation must:

- **refuse** orders that already shipped, and be **safe to repeat** (cancelling twice never refunds twice),
- cancel the shipment **before** refunding, because the carrier can say "too late" and a refund cannot be taken back,
- **never refund** an order it could not cancel, and never "cancel" a paid order it cannot refund,
- treat restocking, loyalty points and the confirmation message as **best-effort**: a failure is logged but does not undo the cancellation,
- be callable from a web controller today and from a mobile API, an admin tool, or a background job tomorrow.

## 4. Implementation

**The front door.** It returns a domain result, never an HTTP type:

```csharp
public interface ICancellationService
{
    Task<CancellationResult> CancelOrderAsync(int orderId, string reason, CancellationToken ct);
}

public enum CancellationStatus { Success, NotFound, AlreadyCancelled, NotCancellable, ShipmentCannotBeCancelled }
```

**The facade.** It sequences the subsystems and owns the failure handling. It contains no pricing, refund or shipping rules of its own:

```csharp
public async Task<CancellationResult> CancelOrderAsync(int orderId, string reason, CancellationToken ct)
{
    var order = await _orders.GetAsync(orderId, ct);
    if (order is null)                              return CancellationResult.NotFound();
    if (order.Status == OrderStatus.Cancelled)      return CancellationResult.AlreadyCancelled();
    if (order.Status is Shipped or Delivered)       return CancellationResult.NotCancellable();

    // 1. Shipment FIRST: it can be refused, and nothing irreversible has happened yet.
    try { await _shipping.CancelShipmentAsync(order.TrackingNumber, ct); }
    catch (ShipmentCannotBeCancelledException) { return CancellationResult.ShipmentCannotBeCancelled(); }

    // 2. Refund SECOND: money going back is the point of no return.
    await _payments.RefundAsync(order.ChargeId!, ct);

    // 3. Record it. A failure here is logged as Critical and rethrown; a retry completes the job.
    order.Status = OrderStatus.Cancelled;
    await _orders.SaveAsync(order, ct);

    // 4. Best-effort follow-ups: logged on failure, never fatal.
    TryBestEffort(() => _inventory.Restock(order.Lines), ...);
    TryBestEffort(() => _loyalty.Revoke(order.CustomerId, order.LoyaltyPoints), ...);
    await TryBestEffortAsync(() => _notifier.NotifyAsync(...), ..., ct);

    return CancellationResult.Success();
}
```

(The real method also skips the shipment and refund steps when the order has no tracking number or charge, and validates its input. See `CancellationService.cs`.)

**The edge.** The controller is the only place that knows HTTP:

```csharp
return result.Status switch
{
    CancellationStatus.Success                   => Ok("Order successfully cancelled."),
    CancellationStatus.NotFound                  => NotFound("Order not found."),
    CancellationStatus.AlreadyCancelled          => Conflict("Order has already been cancelled."),
    CancellationStatus.NotCancellable            => Conflict("Order cannot be cancelled because it has already shipped or been delivered."),
    CancellationStatus.ShipmentCannotBeCancelled => Conflict("The shipment can no longer be cancelled, so the order was left unchanged."),
    _ => throw new ArgumentOutOfRangeException(...)   // an unmapped status is a bug, not a silent 500
};
```

**The registration.**

```csharp
builder.Services.AddScoped<ICancellationService, CancellationService>();   // one front door per request
builder.Services.AddSingleton<IOrderRepository, InMemoryOrderRepository>(); // simulated database
// ...simulated shipping, payments, inventory, loyalty and notifier
```

**The client.** Any caller asks for the job, not the steps:

```csharp
var result = await cancellation.CancelOrderAsync(orderId, "Customer requested cancellation", ct);
```

### Project Structure

```text
Facade/
├── Facade/                          # console app that also contains the controller
│   ├── Controllers/   OrdersController
│   ├── Enums/         OrderStatus, CancellationStatus
│   ├── Exceptions/    ShipmentCannotBeCancelledException
│   ├── Interfaces/    ICancellationService + the six subsystem interfaces
│   ├── Models/        Order, OrderLine, CancelOrderRequest, CancellationResult
│   ├── Services/      CancellationService (the facade) + SIMULATED subsystems
│   └── Program.cs
├── Facade.Tests/                    # xUnit tests
│   ├── Fakes/         one recording fake per subsystem, FakeLogger, FakeCancellationService
│   └── *Tests.cs
└── README.md
```

`Facade.csproj` references the repository's `Shared` project (`..\..\..\Shared\Shared.csproj`) for the demo console helpers, so the folder belongs at `Structural/Facade/`. It uses the ASP.NET Core **shared framework** (`FrameworkReference`), not NuGet packages, so the controller compiles without a web host. The classes in `Services/` other than `CancellationService` are **simulated** stand-ins for real systems.

### Running

```bash
dotnet run --project Structural/Facade/Facade
dotnet test Structural/Facade/Facade.Tests
```

The demo waits for **Enter** at the end. It makes five cancellation requests, two of them for the same order. The `info:` lines come from the console logger, which writes in the background, so they can appear in a slightly different place. Expected output:

<details>
<summary>Expected output (click to expand)</summary>

```text
╔═══════════════════════════════════════════╗
║  Facade Pattern: Order Cancellation Demo  ║
╚═══════════════════════════════════════════╝

▶ Order #1: Paid order with a shipment that has not left
────────────────────────────────────────
[Repository] Retrieving order #1
[Shipping] Cancelling shipment TRACK-001...
[Shipping] Shipment cancelled.
[Payment] Processing refund for CHARGE-001...
[Payment] Refund successful.
[Repository] Order #1 saved.
info: Facade.Services.CancellationService[0]
      Order 1 cancelled.
[Inventory] Restocking items...
[Inventory] Restocked 1x LAPTOP-001
[Inventory] Restocked 2x MOUSE-001
[Loyalty] Revoked 100 points from CUST-001.
[Notification] To: CUST-001
[Notification] Message: Your order #1 has been cancelled. Reason: Customer requested cancellation

  ✔  Success

▶ Order #1: The same order again (cancelling twice is safe)
────────────────────────────────────────
[Repository] Retrieving order #1

  ✘  AlreadyCancelled

▶ Order #2: Pending order: no charge and no shipment
────────────────────────────────────────
[Repository] Retrieving order #2
[Repository] Order #2 saved.
[Inventory] Restocking items...
[Inventory] Restocked 1x KEYBOARD-001
[Loyalty] Revoked 0 points from CUST-002.
[Notification] To: CUST-002
[Notification] Message: Your order #2 has been cancelled. Reason: Customer requested cancellation

info: Facade.Services.CancellationService[0]
      Order 2 cancelled.
  ✔  Success

▶ Order #3: Order that has already shipped
────────────────────────────────────────
[Repository] Retrieving order #3

  ✘  NotCancellable

▶ Order #99: Order that does not exist
────────────────────────────────────────
[Repository] Retrieving order #99

  ✘  NotFound


Press Enter to exit...
```

</details>

## 5. How It Works

```mermaid
classDiagram
    class OrdersController {
        +CancelOrder(orderId, request, ct) IActionResult
    }
    class ICancellationService {
        <<interface>>
        +CancelOrderAsync(orderId, reason, ct) CancellationResult
    }
    class CancellationService {
        +CancelOrderAsync(orderId, reason, ct) CancellationResult
    }
    class IOrderRepository { <<interface>> }
    class IShippingService { <<interface>> }
    class IPaymentGateway { <<interface>> }
    class IInventoryService { <<interface>> }
    class ILoyaltyService { <<interface>> }
    class INotifier { <<interface>> }

    OrdersController --> ICancellationService
    ICancellationService <|.. CancellationService
    CancellationService --> IOrderRepository
    CancellationService --> IShippingService
    CancellationService --> IPaymentGateway
    CancellationService --> IInventoryService
    CancellationService --> ILoyaltyService
    CancellationService --> INotifier
```

| Participant | Responsibility |
|---|---|
| `ICancellationService` / `CancellationService` (facade) | One entry point. Sequences the subsystems and handles failure. |
| Six subsystem interfaces (subsystem) | The real capabilities. They know nothing about the facade. |
| `OrdersController` (client) | Translates HTTP to the facade call, and the result back to a status code. |
| `CancellationResult` | The outcome in domain terms, free of HTTP. |

**Flow of one cancellation**

1. The controller validates the request body (a reason is required, at most 500 characters) and calls the facade.
2. The facade loads the order and returns early for **not found**, **already cancelled** (nothing is touched), or **shipped or delivered**.
3. It cancels the shipment. If the carrier says the parcel has left, it returns `ShipmentCannotBeCancelled` and nothing else has happened.
4. It refunds the charge, then saves the order as cancelled.
5. It restocks, revokes loyalty points and sends the notification. Failures are logged and ignored.
6. The controller maps the result to 200, 404 or 409.

**Why this order: shipment, refund, save**

The shipment is the step that can be refused, and cancelling it is harmless to undo, so it goes first. The refund is the point of no return: once the money has gone back it cannot be taken back, so it happens only after the step that could say no has said yes.

**What the caller sees when something fails**

| Fails at | The caller gets | State left behind |
|---|---|---|
| Order missing, already cancelled, shipped or delivered | A result (`NotFound`, `AlreadyCancelled`, `NotCancellable`) | Nothing |
| Paid order with no charge id | `InvalidOperationException`, Critical log | Nothing |
| Parcel already left | `ShipmentCannotBeCancelled` | Nothing |
| Carrier unreachable | The exception | Nothing refunded or saved |
| Refund fails | The exception | Shipment cancelled, order still `Paid` |
| Save fails after the refund | The exception, Critical log | Shipment cancelled and refunded, order still `Paid`. **Retrying completes it** |
| Restock, loyalty or notification fails | `Success` | Error logged |

**Design choices worth noting**

- **A convenience, not a wall.** The subsystem interfaces stay public. Something that only needs a refund, or only needs to restock, can still use them directly.
- **No HTTP in the facade.** It returns `CancellationResult`, so the same facade can serve a web controller, a mobile API, an admin tool or a job.
- **Expected outcomes are results, faults are exceptions.** A parcel that has left is a normal business outcome. A carrier outage is not.
- **Best-effort steps never throw.** A failed text message must not hide a finished cancellation. Cancellation requested by the caller is still respected.
- **Safe to retry.** The shipment and refund steps must be **idempotent** (cancelling or refunding the same thing twice has no extra effect), so a retry after a partial failure converges. The interface documentation states this requirement, and the simulated subsystems honor it.
- **Bad data stops the job.** A paid order with no charge id can never be refunded, so the facade throws before touching anything instead of cancelling it.
- **Scoped lifetime.** The facade depends on services that are scoped in a real app (such as a database context), so it is scoped too. The simulated repository is a singleton only because it stands in for a database that outlives a request.
- **Fakes that behave like the real thing.** The test repository hands out a copy on every read, like a database. An in-memory repository that returns the same object can hide bugs, such as a retry that looks safe only because the first attempt changed the shared object.

**Testing** uses xUnit and hand-written fakes that record every call, so tests can tell one refund from two:

| Area | Scenarios covered |
|---|---|
| Happy path | Right shipment, charge, lines, points and message; shipment before refund before save; pending order skips shipment and refund |
| Orders that stop early | Unknown order, already cancelled, shipped, delivered: each touches nothing. Cancelling twice refunds once |
| Failures | Parcel already left returns a result and leaves the order untouched; carrier down; refund fails; save fails after the refund (Critical log); retry after a save failure completes with the same charge id; paid order with no charge id |
| Best-effort steps | Inventory, loyalty or notification failing each still return `Success`, run the others, and log the error |
| Input and cancellation | Blank reason; already-cancelled request; cancelled during the refund |
| Controller | Each status maps to the right HTTP code; arguments forwarded; an unmapped status throws |
| Request validation | Reason required, at most 500 characters |

## 6. When to Use It

- Callers must coordinate **several subsystems** to do one common job, in an **order**, with **undo** logic.
- The **same orchestration is copied** in several places and is starting to drift.
- You want a **simple, stable entry point** over something complex or fast-changing (a legacy system, a third-party SDK with many calls).
- You want callers to be testable with **one fake** instead of six.

Skip it when:

- It would wrap **one subsystem** with one call and no coordination. That is a pass-through. (Translating an interface is an Adapter, and adding behavior is a Decorator.)
- Callers need **very different subsets** each time. The facade becomes a flag-laden method or a god class. Prefer a few named methods.
- You want to **forbid** direct access to the subsystems. A facade is a convenience, so use module boundaries for that.
- The facade would hold **business rules**. Keep those in domain services and let the facade only sequence them.

**Common pitfalls**

1. A **god facade** with dozens of methods and dependencies. Split it by use case.
2. **Business logic** (pricing, fraud rules) inside the facade.
3. **HTTP types** in the facade.
4. **Flags** instead of named methods for variations.
5. **No compensation** when a later step fails.
6. **Swallowing** errors from required steps, or failing the whole job because an optional step failed.
7. Coordinating **non-idempotent** steps and then retrying them.
8. A facade "just in case" for a workflow that exists in one place.

## 7. Pros and Cons

**Pros**

- **One place** for the workflow, so a fix or a new rule is made once.
- **Simple callers**: one method, no knowledge of order or undo.
- **Testable**: the workflow is tested once, and callers need one fake.
- **Consistent** behavior across the web, a mobile API, admin tools and jobs.
- **Subsystems stay independent** and know nothing about the facade.

**Cons**

- An extra layer, and a class that can grow into a god object.
- It can hide useful detail if it is made the only way in.
- The facade is a single point where a workflow bug lives, so it needs good tests.
- Some guarantees need more than a facade can give. See the limits below.

**Known limits of this example**

- **Two cancellations at the same moment** can both pass the "already cancelled" check. Prevent this with an optimistic-concurrency check when saving the order, and an idempotent refund keyed by the charge id.
- **A failure between steps** is only recoverable by retrying. For stronger guarantees, persist a `Cancelling` state before the irreversible steps, or use a saga with an outbox. See the references.
- **Compensation can fail too.** If a refund cannot be completed, the order needs manual review.
- **The demo controller has no authentication.** A real API must verify that the caller owns the order or is staff before calling the facade.

## 8. Alternatives

| Approach | Difference |
|---|---|
| Callers orchestrate themselves | No extra layer, but every caller copies the sequence and drifts. |
| **Facade** (this project) | One front door that owns the sequence and the undo. |
| Mediator | Components **talk through** the mediator and depend on it. A facade is one-way, and the subsystems do not know it exists. |
| Adapter | Makes **one** incompatible interface fit. A facade simplifies **many**. |
| Decorator | Adds behavior around **one** object and keeps its interface. |
| Saga / process manager | A durable, multi-step workflow with persisted state and compensation. The heavier relative of a facade for long-running or distributed jobs. |
| Domain events and handlers | Each follow-up (restock, loyalty, notify) reacts to a "cancelled" event instead of being called in sequence. |

> **Adapter translates. Decorator adds. Facade simplifies. Proxy guards.**

## 9. Key Takeaways

- Use a facade when callers repeatedly orchestrate several subsystems and the copies drift.
- A facade is **one front door, not a wall**. Keep the subsystems available.
- Return **domain results**, and let the edge turn them into HTTP.
- **Order the steps on purpose**: do the step that can say no first, and the irreversible step last.
- Make required steps **fail loudly** and optional steps **fail quietly** (logged).
- Make the steps **idempotent**, so a retry after a partial failure is safe.
- Keep business rules **out** of the facade. It sequences and compensates.
- Match the facade's lifetime to its dependencies.

## References

- *Design Patterns: Elements of Reusable Object-Oriented Software*, Gamma, Helm, Johnson, Vlissides
- [Refactoring.Guru: Facade](https://refactoring.guru/design-patterns/facade)
- [Microsoft Learn: Saga pattern](https://learn.microsoft.com/en-us/azure/architecture/patterns/saga)
- [Microsoft Learn: Compensating Transaction pattern](https://learn.microsoft.com/en-us/azure/architecture/patterns/compensating-transaction)
- [Microsoft Learn: Handle errors in ASP.NET Core web APIs](https://learn.microsoft.com/en-us/aspnet/core/web-api/handle-errors)
- [Microsoft Learn: Dependency injection, service lifetimes](https://learn.microsoft.com/en-us/dotnet/core/extensions/dependency-injection)
