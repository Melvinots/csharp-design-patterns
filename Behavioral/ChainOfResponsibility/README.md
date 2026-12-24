# Chain of Responsibility Pattern

> A C# / .NET example of refund approval: a request passes from a fraud check to automatic approval, a team lead and a manager, and the first one who may decide ends the journey.

## 1. Intent

Pass a request along a **chain of handlers**. Each handler decides: do I handle this, or do I pass it on?

It works like a call to customer service. The first person helps if they can, and otherwise connects you to the next one. You only dial one number.

> **Note:** Here the base class of the links is `RefundHandler`, and the concrete handlers are `FraudCheck`, `AutomaticApproval` and `StaffApproval`. Decisions by people are **simulated**: a team lead approves everything within their limit.

## 2. Problem

A shop has rules about who may approve a refund. They all ended up in one method:

```csharp
public string Decide(RefundRequest request)
{
    if (request.EarlierRefunds >= 5)
        return "Rejected: fraud check";
    else if (request.Amount <= 500 && request.DaysSincePurchase <= 30)
        return "Approved: automatic";
    else if (request.Amount <= 5000)
        return "Approved: team lead";
    else if (request.Amount <= 50000)
        return "Approved: manager";

    return "";                              // nobody noticed this case
}
```

- **Every rule lives in one method**, and each change can break the others.
- **The order is fixed in the code.** On holidays there is no team lead, but the method does not know that.
- **A single rule cannot be tested or reused** on its own.
- **The last case is easy to forget.** A refund of 90,000 gives an empty text.

| Change request | Without a chain |
|---|---|
| Add a director for very large refunds | Edit the method |
| Other approval steps during holidays | A second, almost equal method |
| Use the fraud check for exchanges too | Copy it |

## 3. Real-World Scenario

An online store decides about refunds in this order:

| Handler | Decides when | Otherwise |
|---|---|---|
| Fraud check | The customer already had 5 or more refunds this year: **rejected** | Passes on |
| Automatic approval | At most 500, and bought at most 30 days ago: **approved** | Passes on |
| Team lead | At most 5,000: **approved** | Passes on |
| Manager | At most 50,000: **approved** | Passes on |
| *(end of the chain)* | | **Undecided** |

During holidays, the shop uses a shorter chain: only the fraud check and the manager.

## 4. Implementation

**The handler.** Three lines contain the whole pattern:

```csharp
public abstract class RefundHandler(RefundHandler? next)
{
    public RefundDecision Handle(RefundRequest request)
    {
        ArgumentNullException.ThrowIfNull(request);

        return Decide(request)                  // 1. can I decide?
            ?? next?.Handle(request)            // 2. if not, ask the next one
            ?? new RefundDecision(RefundOutcome.Undecided, "Nobody in the chain may decide about this request.");
    }

    protected abstract RefundDecision? Decide(RefundRequest request);
}
```

`a ?? b` means "`a`, or `b` if `a` is null". `next?.Handle(...)` means "call it, but give null if there is no next".

**A concrete handler.** It knows one rule and nothing about its neighbors:

```csharp
public sealed class AutomaticApproval(RefundHandler? next = null) : RefundHandler(next)
{
    private const decimal MaxAmount = 500m;
    private const int MaxDays = 30;

    protected override RefundDecision? Decide(RefundRequest request)
        => request.Amount <= MaxAmount && request.DaysSincePurchase <= MaxDays
            ? new RefundDecision(RefundOutcome.Approved, "Automatic: small and recent")
            : null;                             // not my job
}
```

**Building a chain.** Read it from top to bottom:

```csharp
var chain =
    new FraudCheck(
        new AutomaticApproval(
            new StaffApproval("Team lead", limit: 5_000m,
                new StaffApproval("Manager", limit: 50_000m))));

RefundDecision decision = chain.Handle(request);      // the caller only knows the first link
```

### Project Structure

```text
ChainOfResponsibility/
├── ChainOfResponsibility/             # console app
│   ├── Handlers/        RefundHandler, FraudCheck, AutomaticApproval, StaffApproval
│   ├── Refunds/         RefundRequest, RefundDecision
│   └── Program.cs
├── ChainOfResponsibility.Tests/       # xUnit tests, hand-written fakes (no mocking library)
│   ├── Handlers/        RefundHandlerTests, RefundRulesTests
│   └── Fakes/           FakeHandler
└── README.md
```

`ChainOfResponsibility` references the repository's `Shared` project (for `DemoConsole`), so it builds inside the repository, not on its own.

### Running

```bash
dotnet run --project Behavioral/ChainOfResponsibility/ChainOfResponsibility
dotnet test Behavioral/ChainOfResponsibility/ChainOfResponsibility.Tests
```

The demo waits for **Enter** at the end. It sends five requests through the full chain and one through the holiday chain. Expected output:

<details>
<summary>Expected output (click to expand)</summary>

```text
╔═══════════════════════════════════════════════════════════╗
║  Chain of Responsibility Pattern: Who Approves a Refund?  ║
╚═══════════════════════════════════════════════════════════╝

▶ Fraud check > automatic > team lead > manager
────────────────────────────────────────
  Order  Amount    Days  Outcome    Reason
  --------------------------------------------------------------------------------------
  1001   300.00    5     Approved   Automatic: small and recent
  1002   300.00    60    Approved   Team lead: within the limit
  1003   20000.00  5     Approved   Manager: within the limit
  1004   90000.00  5     Undecided  Nobody in the chain may decide about this request.
  1005   300.00    5     Rejected   Fraud check: 7 refunds this year already

▶ On holidays: fraud check > manager
────────────────────────────────────────
  Order  Amount  Days  Outcome   Reason
  ----------------------------------------------------------
  1001   300.00  5     Approved  Manager: within the limit


Press Enter to exit...
```

</details>

## 5. How It Works

```mermaid
classDiagram
    class RefundHandler {
        <<abstract>>
        -RefundHandler next
        +Handle(request) RefundDecision
        #Decide(request)* RefundDecision
    }
    class FraudCheck
    class AutomaticApproval
    class StaffApproval {
        -string _role
        -decimal _limit
    }
    class RefundRequest {
        +OrderId int
        +Amount decimal
        +DaysSincePurchase int
        +EarlierRefunds int
    }
    class RefundDecision {
        +Outcome RefundOutcome
        +Reason string
    }

    RefundHandler o-- RefundHandler : next
    RefundHandler <|-- FraudCheck
    RefundHandler <|-- AutomaticApproval
    RefundHandler <|-- StaffApproval
    RefundHandler ..> RefundRequest : receives
    RefundHandler ..> RefundDecision : returns
```

| Participant | Responsibility |
|---|---|
| `RefundHandler` (handler) | Asks itself first, then the next link. Gives a clear answer at the end of the chain. |
| `FraudCheck`, `AutomaticApproval`, `StaffApproval` (concrete handlers) | One rule each: a decision, or null for "not my job". |
| `RefundRequest`, `RefundDecision` | What goes in, and what comes out. |
| `Program` (client) | Builds the chain and talks to the first link only. |

**Flow** (order 1002: 300, bought 60 days ago)

```mermaid
sequenceDiagram
    participant Program
    participant Fraud as FraudCheck
    participant Auto as AutomaticApproval
    participant Lead as StaffApproval (team lead)
    participant Manager as StaffApproval (manager)

    Program->>Fraud: Handle(request)
    Note over Fraud: no suspicion
    Fraud->>Auto: Handle(request)
    Note over Auto: too long ago
    Auto->>Lead: Handle(request)
    Note over Lead: within the limit
    Lead-->>Auto: Approved
    Auto-->>Fraud: Approved
    Fraud-->>Program: Approved
    Note over Manager: never asked
```

**Design choices worth noting**

- **Passing on is written once**, in the base class. A concrete handler cannot forget it. This is a small **Template Method**: `Handle` is fixed, `Decide` is the blank.
- **`null` means "not my job"**, which is different from "rejected". Only a real decision stops the chain.
- **The end of the chain has an answer.** `Undecided` with a reason is better than `null`, an empty text or a silent approval.
- **The order is a business rule.** With the fraud check at the end, small refunds would be approved before anyone checks. A test shows this.
- **The next link is set in the constructor.** It cannot be changed later, so a chain can never form a circle and run forever.
- **Team lead and manager are one class** with different values. They differ in *data*, not in *behavior*.
- **Handlers remember nothing about a request**, so one chain can be used for all of them.

**Testing** uses xUnit with hand-written fakes. 20 test cases (each `[InlineData]` row counts). The tests were also checked by putting 22 defects into the code, one at a time: each one turned a test red.

| Area | Scenarios covered |
|---|---|
| The chain, without refund rules | A decision stops it, no decision passes the same request on, the end is undecided, null request |
| Each handler alone | Exactly at and just above every limit |
| All handlers together | The right one decides, very large refunds stay undecided, the order matters |
| Input rules | Invalid requests, roles and limits |

## 6. When to Use It

- Several objects **may** handle a request, and which one depends on the request.
- The handlers or their **order change**, for example per country or season.
- You want to **add or remove a step** without touching the others.

Typical examples: approvals, support levels, validation steps, ASP.NET Core middleware.

Skip it when:

- It is **always clear** who handles the request. Call that object, or use a `switch` or dictionary.
- There are **two or three simple rules** that never change. An `if` is easier to read.
- **Everyone** must react. That is **Observer**.

**Common pitfalls**

1. **No answer at the end** of the chain, so requests disappear.
2. **The wrong order**, such as a general handler before a special one.
3. **A handler that forgets to pass on.** Do it in the base class.
4. **Handlers that know each other**, for example by checking what the next one is.
5. **Very long chains**, where it is hard to see who decided. Always return a reason.

## 7. Pros and Cons

**Pros**

- **One rule per class**, easy to test and reuse.
- **The chain is built like a sentence** and can differ per situation.
- **The caller knows only the first link.**

**Cons**

- The rules are spread over several classes, so you need the chain to understand the whole.
- It is not visible from one handler who will decide in the end.
- Without a good last answer, a request can fall through.

**Known limits**

- **The limits are written in the code.** A real shop would load them from configuration.
- **People decide at once.** Real approvals take hours, so the request would be stored and continued later.
- **`FraudCheck` is very simple.**
- **There is no log** of the handlers that passed. The decision names only the last one.

## 8. Alternatives

| Approach | Difference |
|---|---|
| `if` / `else if` | Fine for a few fixed rules. |
| A list of rules and a loop | `rules.Select(rule => rule.Decide(request)).FirstOrDefault(decision => decision is not null)`. The same result without links between the handlers. A good choice when a handler never needs to do something *after* the next one. |
| Decorator | Same structure: each object holds the next. A decorator **adds something and always continues**. A handler may **stop**. |
| Observer | Tells **everyone**. A chain stops at the **first** one that decides. |
| Strategy | **One** algorithm is chosen in advance. In a chain, the request finds its handler on the way. |
| Command | Turns a request into an object that **knows** its receiver. A chain **searches** for the receiver. |

**You will meet this pattern in ASP.NET Core.** Middleware is a chain:

```csharp
app.Use(async (context, next) =>
{
    if (!IsAllowed(context))
    {
        context.Response.StatusCode = 403;
        return;                     // stops the chain
    }

    await next(context);            // passes the request on
});
```

There, a handler can also do work **after** the next one has finished, for example to measure the time. That is why the order of `app.Use...` calls matters so much.

## 9. Key Takeaways

- Each handler answers one question: **do I decide, or do I pass it on?**
- The caller knows only the **first** link.
- The **order** is part of the business rules. Test it.
- Always define what happens at the **end** of the chain.
- Write the passing-on **once**, in the base class.
- Decorator **always continues**. A chain **may stop**.

## References

- *Design Patterns: Elements of Reusable Object-Oriented Software*, Gamma, Helm, Johnson, Vlissides
- [Refactoring.Guru: Chain of Responsibility](https://refactoring.guru/design-patterns/chain-of-responsibility)
- [Microsoft Learn: ASP.NET Core Middleware](https://learn.microsoft.com/aspnet/core/fundamentals/middleware/)
- [Microsoft Learn: `??` operator](https://learn.microsoft.com/dotnet/csharp/language-reference/operators/null-coalescing-operator)
