# State Pattern

> A C# / .NET example of an online order whose behavior depends on its status: each status is its own class that knows what is allowed, what happens, and which status comes next.

## 1. Intent

Let an object **change its behavior when its internal state changes**. From the outside, it looks as if the object changed its class.

> **Note:** Here the object is `Order` (the *context*), and the base class of its states is `OrderState`. The concrete states are `PendingState`, `PaidState`, `ShippedState`, `DeliveredState` and `CancelledState`. Payments and refunds are **simulated**: no money is moved.

## 2. Problem

An order has a status, and every method checks it:

```csharp
public void Cancel()
{
    if (Status == OrderStatus.Pending)
        Status = OrderStatus.Cancelled;
    else if (Status == OrderStatus.Paid)
    {
        Refund();
        Status = OrderStatus.Cancelled;
    }
    else
        throw new InvalidOperationException("...");
}

public void Pay()
{
    Status = OrderStatus.Paid;          // the check was forgotten: a delivered order can be paid again
}
```

- **Every method repeats the same checks**, and one forgotten check is a real bug: a customer who pays twice.
- **The rules for one status are spread over all methods.** To learn what a paid order can do, you must read everything.
- **A new status means editing every method.**

| Change request | Without a state pattern |
|---|---|
| Add a "Returned" status | Check and edit every method |
| Allow cancelling while shipping | Find the right branch in the right method |
| "What can a customer do now?" | The answer is spread over the whole class |

## 3. Real-World Scenario

An online store follows each order from payment to delivery:

```mermaid
stateDiagram-v2
    [*] --> Pending
    Pending --> Paid : Pay
    Pending --> Cancelled : Cancel (no refund)
    Paid --> Shipped : Ship
    Paid --> Cancelled : Cancel (full refund)
    Shipped --> Delivered : Deliver
    Delivered --> [*]
    Cancelled --> [*]
```

Everything without an arrow is not allowed. A shipped order cannot be cancelled, and nobody can pay twice. Notice that **Cancel** does different things: a paid order gives the money back, a pending order has nothing to give back.

## 4. Implementation

**The state.** The base class refuses every action. That is the safe default:

```csharp
public abstract class OrderState
{
    public abstract OrderStatus Status { get; }

    public virtual OrderState Pay() => throw NotAllowed("pay for");
    public virtual OrderState Ship() => throw NotAllowed("ship");
    public virtual OrderState Deliver() => throw NotAllowed("deliver");
    public virtual OrderState Cancel(Order order) => throw NotAllowed("cancel");

    private InvalidOperationException NotAllowed(string action)
        => new($"Cannot {action} an order that is {Status}.");
}
```

**The concrete states.** Each overrides only what it allows, and returns the **next** state:

```csharp
public sealed class PaidState : OrderState
{
    public override OrderStatus Status => OrderStatus.Paid;

    public override OrderState Ship() => new ShippedState();

    public override OrderState Cancel(Order order)
    {
        order.Refund();
        return new CancelledState();
    }
}

public sealed class DeliveredState : OrderState         // a final state: nothing is allowed
{
    public override OrderStatus Status => OrderStatus.Delivered;
}
```

**The context.** The order passes each action to its state. There is no `if` on the status:

```csharp
public sealed class Order
{
    private OrderState _state = new PendingState();

    public OrderStatus Status => _state.Status;

    public void Pay() => _state = _state.Pay();

    public void Ship(string trackingNumber)
    {
        ArgumentException.ThrowIfNullOrWhiteSpace(trackingNumber);

        _state = _state.Ship();                         // throws if not allowed...
        TrackingNumber = trackingNumber;                // ...so this line is never reached
    }

    public void Cancel() => _state = _state.Cancel(this);
}
```

**Using it.** The caller never sees a state class:

```csharp
var order = new Order(1001, 1250.50m);

order.Pay();
order.Ship("DHL-001");
order.Cancel();             // InvalidOperationException: Cannot cancel an order that is Shipped.
```

### Project Structure

```text
State/
├── State/                             # console app
│   ├── Orders/          Order, OrderStatus
│   ├── States/          OrderState, PendingState, PaidState, ShippedState,
│   │                    DeliveredState, CancelledState
│   └── Program.cs
├── State.Tests/                       # xUnit tests, no mocking library
│   ├── Orders/          OrderTransitionTests, OrderTests
│   └── TestData.cs
└── README.md
```

`State` references the repository's `Shared` project (for `DemoConsole`), so it builds inside the repository, not on its own.

### Running

```bash
dotnet run --project Behavioral/State/State
dotnet test Behavioral/State/State.Tests
```

The demo waits for **Enter** at the end. It takes one order from payment to delivery, trying some forbidden actions on the way, and then cancels an unpaid and a paid order. Expected output:

<details>
<summary>Expected output (click to expand)</summary>

```text
╔═══════════════════════════════════════╗
║  State Pattern: The Life of an Order  ║
╚═══════════════════════════════════════╝

▶ Order 1001: from payment to delivery
────────────────────────────────────────
  Status          : Pending
  ✘  Ship: Cannot ship an order that is Pending.
  ✔  Pay: the order is now Paid
  ✘  Pay: Cannot pay for an order that is Paid.
  ✔  Ship: the order is now Shipped
  ✘  Cancel: Cannot cancel an order that is Shipped.
  ✔  Deliver: the order is now Delivered
  Tracking number : DHL-001

▶ Cancel does something different in each state
────────────────────────────────────────
  ✔  Cancel: the order is now Cancelled
  Refunded        : 0.00
  ✔  Pay: the order is now Paid
  ✔  Cancel: the order is now Cancelled
  Refunded        : 300.00

Press Enter to exit...
```

</details>

## 5. How It Works

```mermaid
classDiagram
    class Order {
        -OrderState _state
        +Status OrderStatus
        +TrackingNumber string
        +RefundedAmount decimal
        +Pay()
        +Ship(trackingNumber)
        +Deliver()
        +Cancel()
        ~Refund()
    }
    class OrderState {
        <<abstract>>
        +Status OrderStatus
        +Pay() OrderState
        +Ship() OrderState
        +Deliver() OrderState
        +Cancel(order) OrderState
    }
    class PendingState
    class PaidState
    class ShippedState
    class DeliveredState
    class CancelledState

    Order o-- OrderState : current state
    OrderState <|-- PendingState
    OrderState <|-- PaidState
    OrderState <|-- ShippedState
    OrderState <|-- DeliveredState
    OrderState <|-- CancelledState
    PaidState ..> Order : refunds
```

| State | Pay | Ship | Deliver | Cancel |
|---|---|---|---|---|
| Pending | → Paid | ✘ | ✘ | → Cancelled |
| Paid | ✘ | → Shipped | ✘ | → Cancelled, with refund |
| Shipped | ✘ | ✘ | → Delivered | ✘ |
| Delivered | ✘ | ✘ | ✘ | ✘ |
| Cancelled | ✘ | ✘ | ✘ | ✘ |

| Participant | Responsibility |
|---|---|
| `Order` (context) | Holds the order's data and its current state. Passes every action to the state. |
| `OrderState` (state) | Lists all actions and refuses them by default. |
| `PendingState`, `PaidState`, ... (concrete states) | Allow some actions, do the work, and return the next state. |
| `OrderStatus` | A simple label for display. |
| `Program` (client) | Calls `Order` only. |

**Flow** (cancelling a paid order)

```mermaid
sequenceDiagram
    participant Program
    participant Order
    participant Paid as PaidState

    Program->>Order: Cancel()
    Order->>Paid: Cancel(order)
    Paid->>Order: Refund()
    Paid-->>Order: new CancelledState
    Note over Order: _state = CancelledState
    Program->>Order: Pay()
    Order-->>Program: InvalidOperationException
```

1. The client calls an action on the order.
2. The order passes it to its current state.
3. The state does its work and returns the next state, or throws if the action is not allowed.
4. The order stores the returned state. The next action goes to **that** object, so the order now behaves differently.

**Design choices worth noting**

- **Refusing is the default.** A state lists only what it allows. A forgotten rule gives an error message, not a second payment.
- **States return the next state, and only the order stores it.** The state changes in one visible way: `_state = ...`.
- **A refused action changes nothing.** The state throws before anything is assigned, so a failed `Ship` leaves no tracking number behind.
- **States hold no data.** Data such as the tracking number belongs to the order, because it must survive a change of state.
- **`OrderStatus` is only a label.** It is useful for display or a database column. If you write `if (order.Status == ...)` to decide behavior, that code belongs in a state.
- **`Refund` is `internal`.** The states can call it, but code in other projects cannot refund an order without cancelling it.
- **An abstract class instead of an interface**, because the default behavior and the error message are shared.

**Testing** uses xUnit. 30 test cases (each `[InlineData]` or `[MemberData]` row counts). The tests were also checked by putting 21 defects into the code, one at a time: each one turned a test red.

| Area | Scenarios covered |
|---|---|
| Allowed actions | All 5 arrows in the diagram |
| Refused actions | All 15 other combinations: an exception that names the action and the status, and nothing on the order changes |
| Behavior per state | Cancelling refunds a paid order only |
| Order data | Starting values, tracking number, two orders do not share a state |
| Input rules | Blank tracking number, invalid id and total |

The test lists only the **allowed** combinations and calculates the refused ones. A new status is therefore expected to refuse everything until it is added to the list.

## 6. When to Use It

- An object **behaves differently depending on its status**, not just shows a different label.
- Several methods contain the **same `if` or `switch`** on that status.
- There are clear rules about **which status can follow which**.

Typical examples: orders, documents (draft, review, published), support tickets, media players, network connections.

Skip it when:

- There are **two states and one or two checks**. A `bool` and an `if` are clearer.
- The status is **only information**, and nothing behaves differently.
- The rules are **only a table** of allowed changes, with no different behavior. A dictionary of `(status, action) → next status` is shorter.

**Common pitfalls**

1. **Still checking the enum** in the context or the caller.
2. **Data kept in a state object**, which is lost at the next change.
3. **Allowing by default**, so a forgotten rule becomes a bug.
4. **Changing data before the state has agreed.**
5. **States that change the context from many places**, so nobody can see where the state changes.

## 7. Pros and Cons

**Pros**

- **Everything about one status is in one class.**
- **Invalid actions are impossible by default.**
- **No repeated status checks** in the order.
- **A new status is mostly a new class**, plus the states that lead to it.

**Cons**

- Many small classes: six for five statuses.
- The overall flow is spread over the classes, so a diagram helps.
- A new **action** changes the base class and every state that allows it.
- States know their next state, so they depend on each other.

**Known limits**

- **Orders always start as pending.** Loading one from a database would need a way to turn a stored status back into a state.
- **Payment and refund are simulated.** Real ones can fail and would be `async`. The state should then change only after they succeed.
- **Only full refunds.** There are no partial refunds or returns.
- **`Order` is not thread-safe.** Two simultaneous `Pay` calls could both succeed. A real shop would handle this in the database.

## 8. Alternatives

| Approach | Difference |
|---|---|
| `if` / `switch` on an enum | Fine for a few checks. Repeats itself as statuses and actions grow. |
| Transition table | A dictionary of allowed changes. Short, but it has no place for behavior such as the refund. |
| State machine library, for example [Stateless](https://github.com/dotnet-state-machine/stateless) | Useful for large workflows. One more dependency, and more than you need here. |
| Strategy | Same structure, different purpose. See below. |

**State or Strategy?** The class diagrams look almost the same. Compare this project with the Strategy example in this repository:

| | Strategy (`ShoppingCart`) | State (`Order`) |
|---|---|---|
| What varies | **How** one thing is calculated | **What** the object can do right now |
| Who switches | The **client**: `cart.ApplyDiscount(...)` | The **object itself**, as a result of an action |
| Do they know each other? | No. A discount knows no other discount. | Yes. `PaidState` returns `ShippedState`. |
| Does the caller see it? | Yes, the caller chooses it | No, the caller only sees `Order` |

> **With Strategy, someone chooses the behavior. With State, the behavior follows from what happened.**

## 9. Key Takeaways

- Turn each status into a **class** when behavior depends on it.
- **Refuse by default**, and let each state list what it allows.
- Let states return the next state, and change it in **one place**.
- Keep **data in the context** and behavior in the states.
- Use an enum as a **label**, not to decide behavior.
- Strategy is **chosen from outside**. State **changes from inside**.

## References

- *Design Patterns: Elements of Reusable Object-Oriented Software*, Gamma, Helm, Johnson, Vlissides
- [Refactoring.Guru: State](https://refactoring.guru/design-patterns/state)
- [Microsoft Learn: `virtual` methods](https://learn.microsoft.com/dotnet/csharp/language-reference/keywords/virtual)
