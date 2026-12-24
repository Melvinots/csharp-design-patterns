# Observer Pattern

> A C# / .NET example of an order tracker that announces every status change: customer emails, loyalty points and the warehouse board each react in their own way, and the tracker knows none of them.

## 1. Intent

Define a **one-to-many** relationship between objects: when one object changes, all objects that depend on it are **notified automatically**.

It works like a newsletter. The sender keeps a list of subscribers and does not know what they do with each issue. Anyone can subscribe or leave at any time.

> **Note:** Here the sender (the *subject*) is `OrderTracker` and the subscribers implement `IOrderObserver`. C# has this pattern built in, as **events**. This project writes it out by hand to show how it works. See [Observer and C# events](#observer-and-c-events).

## 2. Problem

When the status of an order changes, several parts of the shop must react. The first version calls them all:

```csharp
public class OrderTracker(CustomerEmails emails, LoyaltyProgram loyalty, WarehouseBoard warehouse)
{
    public void UpdateStatus(int orderId, OrderStatus status)
    {
        // ...change the status

        emails.Send(...);
        if (status == OrderStatus.Delivered) loyalty.AddPoints(...);
        if (status == OrderStatus.Shipped) warehouse.Remove(...);
    }
}
```

- **The tracker knows everyone.** Its real job is one line; the rest is other people's work.
- **Every new reaction edits the tracker**, which can break the existing ones.
- **One failure stops the rest.** If the mail server is down, the customer gets no points either.
- **Nothing can be switched off at runtime.**

| Change request | Without an observer |
|---|---|
| Send a text message on delivery | Edit the tracker and its constructor |
| Switch emails off during maintenance | Another `if` and a setting in the tracker |
| Test the tracker | Create emails, loyalty and warehouse too |

## 3. Real-World Scenario

An online store tracks its orders. Each change is interesting to different parts of the shop, for different reasons:

| Observer | Placed | Shipped | Delivered |
|---|---|---|---|
| `CustomerEmails` | Sends an email | Sends an email | Sends an email |
| `LoyaltyProgram` | - | - | Adds points |
| `WarehouseBoard` | Adds the order to the list | Removes it | - |

More will come: text messages, sales reports, fraud checks. The tracker should not change for any of them.

## 4. Implementation

**The observer.** One method, called for every change:

```csharp
public interface IOrderObserver
{
    void OnStatusChanged(OrderStatusChanged change);
}

public sealed record OrderStatusChanged(Order Order, OrderStatus Status);
```

**A concrete observer.** It decides by itself what is interesting:

```csharp
public sealed class LoyaltyProgram : IOrderObserver
{
    private readonly Dictionary<string, int> _points = [];

    public void OnStatusChanged(OrderStatusChanged change)
    {
        if (change.Status != OrderStatus.Delivered)
            return;

        var email = change.Order.CustomerEmail;
        _points[email] = GetPoints(email) + (int)(change.Order.Total / 100m);
    }
}
```

**The subject.** It keeps a list and notifies everyone on it:

```csharp
public sealed class OrderTracker
{
    private readonly List<IOrderObserver> _observers = [];

    public IDisposable Subscribe(IOrderObserver observer)
    {
        // ...reject null and duplicates

        _observers.Add(observer);
        return new Subscription(() => _observers.Remove(observer));
    }

    public void UpdateStatus(int orderId, OrderStatus status)
    {
        // ...find the order, stop if the status is the same, store the new one

        Notify(change);
    }

    private void Notify(OrderStatusChanged change)
    {
        var errors = new List<Exception>();

        foreach (var observer in _observers.ToArray())
        {
            try
            {
                observer.OnStatusChanged(change);
            }
            catch (Exception ex)
            {
                errors.Add(ex);
            }
        }

        if (errors.Count > 0)
            throw new AggregateException("The status was changed, but some observers failed.", errors);
    }
}
```

**Connecting them.** `Program` is the only place that knows both sides:

```csharp
var tracker = new OrderTracker();
var emailSubscription = tracker.Subscribe(emails);
tracker.Subscribe(loyalty);

tracker.UpdateStatus(1001, OrderStatus.Shipped);       // both are notified

emailSubscription.Dispose();                           // emails are switched off
```

### Project Structure

```text
Observer/
├── Observer/                          # console app
│   ├── Orders/          Order, OrderStatus
│   ├── Tracking/        OrderTracker, IOrderObserver, OrderStatusChanged
│   ├── Observers/       CustomerEmails, LoyaltyProgram, WarehouseBoard
│   └── Program.cs
├── Observer.Tests/                    # xUnit tests, hand-written fakes (no mocking library)
│   ├── Tracking/        OrderTrackerTests
│   ├── Observers/       ObserverTests
│   └── Fakes/           FakeObserver
└── README.md
```

`Tracking/` never refers to `Observers/`. The dependency goes one way only. `Observer` references the repository's `Shared` project (for `DemoConsole`), so it builds inside the repository, not on its own.

### Running

```bash
dotnet run --project Behavioral/Observer/Observer
dotnet test Behavioral/Observer/Observer.Tests
```

The demo waits for **Enter** at the end. It follows one order, and switches emails off before the last step. Expected output:

<details>
<summary>Expected output (click to expand)</summary>

```text
╔═══════════════════════════════════════════════════════╗
║  Observer Pattern: Who Wants to Know About an Order?  ║
╚═══════════════════════════════════════════════════════╝

▶ One change, three different reactions
────────────────────────────────────────
  ✔  Order 1001 is placed
  Emails sent     : 1
  Last email      : To alice@example.com: order 1001 is Placed
  Orders to pack  : 1
  Alice's points  : 0

  ✔  Order 1001 is shipped
  Emails sent     : 2
  Last email      : To alice@example.com: order 1001 is Shipped
  Orders to pack  : 0
  Alice's points  : 0

▶ Emails are switched off, the others continue
────────────────────────────────────────
  ✔  Order 1001 is delivered
  Emails sent     : 2
  Last email      : To alice@example.com: order 1001 is Shipped
  Orders to pack  : 0
  Alice's points  : 12


Press Enter to exit...
```

</details>

## 5. How It Works

```mermaid
classDiagram
    class OrderTracker {
        -List~IOrderObserver~ _observers
        +Subscribe(observer) IDisposable
        +Place(order)
        +UpdateStatus(orderId, status)
        +GetStatus(orderId) OrderStatus
        -Notify(change)
    }
    class IOrderObserver {
        <<interface>>
        +OnStatusChanged(change)
    }
    class OrderStatusChanged {
        <<immutable>>
        +Order Order
        +Status OrderStatus
    }
    class CustomerEmails
    class LoyaltyProgram
    class WarehouseBoard

    OrderTracker o-- "many" IOrderObserver : notifies
    OrderTracker ..> OrderStatusChanged : creates
    IOrderObserver ..> OrderStatusChanged : receives
    IOrderObserver <|.. CustomerEmails
    IOrderObserver <|.. LoyaltyProgram
    IOrderObserver <|.. WarehouseBoard
```

| Participant | Responsibility |
|---|---|
| `OrderTracker` (subject) | Knows the status of each order and notifies its observers. Never knows who they are. |
| `IOrderObserver` (observer) | The only thing the tracker knows about its subscribers. |
| `CustomerEmails`, `LoyaltyProgram`, `WarehouseBoard` (concrete observers) | React in their own way, or ignore the message. They do not know each other. |
| `OrderStatusChanged` | The message: which order, and its new status. |
| `Program` (client) | Subscribes the observers. |

**Flow**

```mermaid
sequenceDiagram
    participant Program
    participant Tracker as OrderTracker
    participant Emails as CustomerEmails
    participant Loyalty as LoyaltyProgram

    Program->>Tracker: Subscribe(emails)
    Program->>Tracker: Subscribe(loyalty)
    Program->>Tracker: UpdateStatus(1001, Delivered)
    Note over Tracker: stores the new status first
    Tracker->>Emails: OnStatusChanged(change)
    Note over Emails: sends an email
    Tracker->>Loyalty: OnStatusChanged(change)
    Note over Loyalty: adds points
    Tracker-->>Program: done
```

1. Observers subscribe to the tracker.
2. Someone updates the status of an order.
3. If the status is really different, the tracker stores it and creates one message.
4. The tracker gives the message to every observer, one after another.
5. Each observer decides what to do with it.
6. Disposing a subscription takes that observer off the list.

**Design choices worth noting**

- **The status is stored before anyone is notified.** An observer that asks `GetStatus` gets the new value.
- **No change, no message.** Setting the same status twice does not send two emails.
- **One broken observer does not silence the others.** Everyone is notified first, and then all errors are thrown together as an `AggregateException`. The status change itself stays.
- **Notifying works on a copy of the list** (`ToArray`). An observer may unsubscribe while it is being notified, and changing a list during a `foreach` over it throws in C#.
- **`Subscribe` returns an `IDisposable`.** Whoever holds it can stop the subscription, and nobody can remove someone else's.
- **The message contains the data** (called *push*). Observers do not need the tracker, so each can be tested by handing it a message.
- **The message is immutable.** All observers get the same object, so none may change it for the next one.

### Observer and C# events

C# has a keyword for this pattern. The same idea in its shortest form:

```csharp
public class OrderTracker
{
    public event EventHandler<OrderStatusChanged>? StatusChanged;

    private void Notify(OrderStatusChanged change) => StatusChanged?.Invoke(this, change);
}

tracker.StatusChanged += (sender, change) => Console.WriteLine(change.Status);
```

| This project | C# event |
|---|---|
| `IOrderObserver` | A method with the right parameters |
| `Subscribe(observer)` | `+=` |
| `subscription.Dispose()` | `-=` |
| `Notify` loops over the list | `StatusChanged?.Invoke(...)` |
| A failing observer does not stop the others | The first exception **stops** the remaining handlers |
| Subscribing twice is rejected | Allowed: the handler runs twice |

In everyday C# code, **use an event** unless you need the extra control. .NET also has the interfaces `IObservable<T>` and `IObserver<T>`, which are meant for streams of data.

**Testing** uses xUnit with hand-written fakes. 18 test cases. The tests were also checked by putting 22 defects into the code, one at a time: each one turned a test red.

| Area | Scenarios covered |
|---|---|
| Notifying | Every observer gets every change in order, no message for the same status, the new status is visible to observers, no observers at all |
| Subscribing | Late subscribers, stopping one observer only, stopping while being notified, subscribing twice, an old subscription cannot end a new one |
| Errors | A broken observer does not stop the others, and the error is reported |
| Each observer, without a tracker | One email per change, points only on delivery and only for full hundreds, points per customer, the packing list |
| Input rules | Null, unknown order, order placed twice, invalid order values |

## 6. When to Use It

- One change must trigger **several independent reactions**.
- The object that changes **should not know** who reacts.
- Reactions are **added or removed at runtime**.

Typical examples: UI events (button clicked), stock alerts, live dashboards, cache updates.

Skip it when:

- There is **exactly one** reaction and it will stay that way. Call it directly.
- The order of the reactions **matters**, or one needs the result of another. Write the steps out, for example in a **Facade**.
- The change must be **undone if a reaction fails**. Observers run after the fact.
- The reactions run in **another application**. Use a message queue.

**Common pitfalls**

1. **Forgetting to unsubscribe.** The subject keeps a reference, so the observer is never removed from memory. This is a well-known cause of memory leaks in .NET.
2. **Endless loops**: an observer changes the subject, which notifies the observer again.
3. **Relying on the order** of the observers.
4. **Slow observers.** The caller waits for all of them.
5. **Hiding errors** in an empty `catch`.
6. **Too many events.** When everything reacts to everything, nobody can follow the code.

## 7. Pros and Cons

**Pros**

- **A new reaction does not touch the tracker.**
- **Observers are independent** of each other and easy to test.
- **Flexible at runtime:** subscribe and unsubscribe at any moment.

**Cons**

- **Harder to follow.** `UpdateStatus` does not show what will happen; you must find the subscribers.
- Forgotten subscriptions cause memory leaks.
- The caller pays the time of every observer.

**Known limits**

- **Everything runs one after another on the same thread.** Real emails would be `async` and probably sent from a queue.
- **A message is not repeated.** If the email fails, nobody tries again.
- **The tracker does not check the order of statuses.** Going from delivered back to shipped is accepted, and delivering again would give the points twice. Combine it with the **State** pattern to prevent that.
- **Not thread-safe.**
- **Emails are simulated.**

## 8. Alternatives

| Approach | Difference |
|---|---|
| C# `event` | The built-in version. The best choice for most code. |
| Direct calls | Simple and easy to follow. Good for one or two fixed reactions. |
| Facade | Calls several services **on purpose**, in a fixed order, and knows them all. Observer does not know who listens. |
| Mediator | Objects talk **to each other** through a central object that contains the rules. Observer only passes news **one way**. |
| Chain of Responsibility | A request goes along a chain until **one** handler takes it. Observer tells **all** of them. |
| Message queue (for example RabbitMQ) | The same idea between applications. Messages can survive a crash, at the cost of more infrastructure. |

**Observer and State together:** in this repository's State example, `Order` decides **whether** a change is allowed. Observer tells others **that** it happened.

## 9. Key Takeaways

- The subject announces **what happened**, not what others should do.
- The subject depends on an **interface**, never on concrete observers.
- **Store the change first**, then notify.
- Decide what happens when an observer **fails**.
- Always think about **unsubscribing**.
- In C#, reach for an **`event`** first.

## References

- *Design Patterns: Elements of Reusable Object-Oriented Software*, Gamma, Helm, Johnson, Vlissides
- [Refactoring.Guru: Observer](https://refactoring.guru/design-patterns/observer)
- [Microsoft Learn: Events](https://learn.microsoft.com/dotnet/csharp/programming-guide/events/)
- [Microsoft Learn: Observer design pattern](https://learn.microsoft.com/dotnet/standard/events/observer-design-pattern)
