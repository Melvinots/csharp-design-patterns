# Iterator Pattern

> A C# / .NET example of an order history that arrives page by page from a slow service, while the calling code only writes `foreach`. The next page is loaded at the moment it is needed, and not before.

## 1. Intent

Visit the elements of a collection **one after another**, without knowing how the collection stores them.

It works like the "next" button of a music player. You press it to get the next song. Whether the songs are on the device or come from the internet is not your concern.

> **Note:** C# has this pattern built in: `IEnumerable<T>` is something you can loop over, `IEnumerator<T>` is the iterator, and `foreach` uses both. This project contains one iterator **written by hand** (`OrderIterator`), to show how it works, and the same with **`yield return`** (`OrderHistoryWithYield`), which is what you would write in a real project.

## 2. Problem

A web service returns orders in pages of a fixed size. Everyone who needs orders writes the same code:

```csharp
var pageNumber = 1;
OrderPage page;

do
{
    page = source.LoadPage(pageNumber);

    foreach (var order in page.Orders)
    {
        // ...the one line that is really interesting
    }

    pageNumber++;
}
while (page.HasMore);
```

- **Every caller must know about pages**, although it only wants orders.
- **The loop is copied**, with chances for mistakes: starting at 0, forgetting the last page, stopping at an empty one.
- **LINQ does not work.** There is no `First(...)` or `Where(...)` over "all pages".
- **Loading everything into a list first** is simple, but slow, even if the caller needs only the first order.

| Change request | Without an iterator |
|---|---|
| Find the first order above 500 | Another copy of the loop, with a `break` in two places |
| The service changes to another kind of paging | Edit every loop |
| Use the same code for a normal list | Write it again |

## 3. Real-World Scenario

An online store shows statistics about a customer's order history. The history is kept by another service, which returns three orders at a time, and each call takes a while. The code that uses the history should look as if the orders were in a list, but should not load more pages than it needs.

## 4. Implementation

**The two interfaces**, which are already part of .NET (shortened):

```csharp
public interface IEnumerable<T>            // "you can loop over me"
{
    IEnumerator<T> GetEnumerator();
}

public interface IEnumerator<T>            // "I remember where one loop is"
{
    bool MoveNext();                       // go to the next element; false at the end
    T Current { get; }                     // the element at this position
}
```

**The collection.** It gives out a new iterator for every loop:

```csharp
public sealed class OrderHistory : IEnumerable<Order>
{
    private readonly IOrderSource _source;

    // ...

    public IEnumerator<Order> GetEnumerator() => new OrderIterator(_source);
}
```

**The iterator, by hand.** Three fields remember the position:

```csharp
public sealed class OrderIterator(IOrderSource source) : IEnumerator<Order>
{
    private OrderPage? _page;
    private int _pageNumber;
    private int _index = -1;                                    // before the first order

    public bool MoveNext()
    {
        _index++;

        while (_page is null || _index >= _page.Orders.Count)   // the page is finished
        {
            if (_page is { HasMore: false })
                return false;

            _page = source.LoadPage(_pageNumber + 1);
            _pageNumber++;
            _index = 0;
        }

        return true;
    }

    // ...Current, Reset, Dispose
}
```

**The same with `yield return`.** The compiler creates a class like the one above for you:

```csharp
public IEnumerator<Order> GetEnumerator()
{
    for (var pageNumber = 1; ; pageNumber++)
    {
        var page = _source.LoadPage(pageNumber);

        foreach (var order in page.Orders)
        {
            yield return order;                 // pauses here until the caller asks for the next order
        }

        if (!page.HasMore)
            yield break;
    }
}
```

**Using it.** Nobody sees a page:

```csharp
foreach (var order in new OrderHistory(source)) { /* ... */ }

var firstLarge = new OrderHistory(source).First(order => order.Total > 500m);
```

### Project Structure

```text
Iterator/
├── Iterator/                          # console app
│   ├── Orders/          Order, IOrderSource, OrderPage, SimulatedOrderSource
│   ├── Paging/          OrderHistory, OrderIterator          (written by hand)
│   │                    OrderHistoryWithYield                (written by the compiler)
│   └── Program.cs
├── Iterator.Tests/                    # xUnit tests, hand-written fakes (no mocking library)
│   ├── Paging/          OrderHistoryTests, OrderIteratorTests, SimulatedOrderSourceTests
│   └── Fakes/           FakeOrderSource
└── README.md
```

`Iterator` references the repository's `Shared` project (for `DemoConsole`), so it builds inside the repository, not on its own.

### Running

```bash
dotnet run --project Behavioral/Iterator/Iterator
dotnet test Behavioral/Iterator/Iterator.Tests
```

The demo waits for **Enter** at the end. It shows when each page is loaded, stops a search early, and shows a common mistake. Expected output:

<details>
<summary>Expected output (click to expand)</summary>

```text
╔═══════════════════════════════════════════════╗
║  Iterator Pattern: An Order History in Pages  ║
╚═══════════════════════════════════════════════╝

▶ A simple foreach over 7 orders, 3 per page
────────────────────────────────────────
  Order  Total   Pages loaded so far
  ------------------------------------
  1001   250.00  1
  1002   90.00   1
  1003   120.00  1
  1004   60.00   2
  1005   700.00  2
  1006   45.00   2
  1007   310.00  3

▶ Stop early: the first order above 500
────────────────────────────────────────
  Found           : Order 1005
  Pages loaded    : 2 of 3

▶ The same with yield return
────────────────────────────────────────
  Found           : Order 1005
  Pages loaded    : 2 of 3

▶ Careful: every loop starts again
────────────────────────────────────────
  Number of orders: 7
  Highest total   : 700.00
  Pages loaded    : 6
  ℹ  Two questions, so all 3 pages were loaded twice. ToList() would load them once.

Press Enter to exit...
```

</details>

## 5. How It Works

```mermaid
classDiagram
    class IEnumerable~Order~ {
        <<interface>>
        +GetEnumerator() IEnumerator
    }
    class IEnumerator~Order~ {
        <<interface>>
        +Current Order
        +MoveNext() bool
    }
    class OrderHistory {
        -IOrderSource _source
        +GetEnumerator() IEnumerator
    }
    class OrderIterator {
        -OrderPage _page
        -int _pageNumber
        -int _index
        +Current Order
        +MoveNext() bool
    }
    class IOrderSource {
        <<interface>>
        +LoadPage(pageNumber) OrderPage
    }

    IEnumerable~Order~ <|.. OrderHistory
    IEnumerator~Order~ <|.. OrderIterator
    OrderHistory ..> OrderIterator : creates one per loop
    OrderIterator --> IOrderSource : loads pages
```

| Participant | Responsibility |
|---|---|
| `IEnumerable<Order>` (aggregate interface) | Promises that you can loop over it. |
| `OrderHistory` (concrete aggregate) | Creates a new iterator for each loop. |
| `IEnumerator<Order>` (iterator interface) | `MoveNext` and `Current`. |
| `OrderIterator` (concrete iterator) | Remembers the position of **one** loop and loads pages. |
| `OrderHistoryWithYield` | Both roles in one short method. |
| `IOrderSource` | The slow service. |

**What `foreach` really does**

```csharp
foreach (var order in history)          // you write this
    Console.WriteLine(order.Id);

using var iterator = history.GetEnumerator();       // the compiler makes roughly this
while (iterator.MoveNext())
{
    var order = iterator.Current;
    Console.WriteLine(order.Id);
}
```

**Flow** (3 orders per page)

```mermaid
sequenceDiagram
    participant Loop as foreach
    participant Iterator as OrderIterator
    participant Source as IOrderSource

    Loop->>Iterator: MoveNext()
    Iterator->>Source: LoadPage(1)
    Iterator-->>Loop: true (order 1001)
    Loop->>Iterator: MoveNext()
    Iterator-->>Loop: true (order 1002)
    Loop->>Iterator: MoveNext()
    Iterator-->>Loop: true (order 1003)
    Loop->>Iterator: MoveNext()
    Note over Iterator: page finished
    Iterator->>Source: LoadPage(2)
    Iterator-->>Loop: true (order 1004)
```

**Design choices worth noting**

- **The position is in the iterator, not in the collection.** Every loop gets its own iterator, so two loops can run at the same time.
- **Nothing is loaded before it is needed** (called *lazy*). Creating the history loads nothing, and `First(...)` stops after page 2 of 3.
- **An empty page is not the end.** Only `HasMore` decides. That is why there is a `while` and not an `if`.
- **`Current` throws when there is no current order**, instead of returning something wrong.
- **`Reset` is not supported.** It is an old part of the interface that `foreach` never uses.

**One difference between the two versions:** if loading a page fails, the hand-written iterator can be asked again and retries that page. An iterator made with `yield` is **finished** after an exception.

**Testing** uses xUnit with hand-written fakes. 27 test cases (each `[InlineData]` row counts). The tests were also checked by putting 21 defects into the code, one at a time: each one turned a test red.

| Area | Scenarios covered |
|---|---|
| Both versions, with the same tests | All pages in order, empty pages, no orders, nothing loaded too early, stopping early, loops start again, two loops at once, behavior after the end |
| Hand-written iterator only | `Current` before the start and after the end, a failed page is tried again, `Reset` |
| Simulated source | Full and empty pages, the last page, invalid values |

The shared tests are in an abstract class with two small subclasses, one per version. xUnit runs every test for both.

## 6. When to Use It

- The data comes **in parts** (pages, files, a database), but callers want one sequence.
- Callers should **not know the structure**: a list, a tree or a service.
- The data is **large or endless**, and callers often need only a part.

Skip it when:

- You have a **list or an array**. They already are `IEnumerable<T>`; return them.
- Callers need the **number** of elements or access **by position**. Use `IReadOnlyList<T>`.
- All elements are always needed several times. Load them into a list once.

**Common pitfalls**

1. **Looping twice without noticing.** `Count()` and then `Max()` load everything two times, as the demo shows. Use `ToList()` once if you need the data again.
2. **Changing a list during a `foreach`** over it. .NET throws an `InvalidOperationException`.
3. **Checks inside a `yield` method run late**: only when the loop starts. Here the null check is in the constructor, so it runs at once.
4. **Assuming the end** at the first empty page.
5. **Not disposing an iterator** used by hand. `foreach` does it for you.

## 7. Pros and Cons

**Pros**

- **Simple calling code:** `foreach` and all of LINQ work.
- **Only the needed data is loaded.**
- **The paging rules are in one place.**
- **Several loops at the same time** are no problem.

**Cons**

- **Hidden cost:** a harmless-looking `foreach` can call a slow service.
- Every loop repeats the work.
- Errors appear in the middle of a loop, not at the start.

**Known limits**

- **Loading blocks the thread.** A real service call should be asynchronous, with `IAsyncEnumerable<Order>` and `await foreach`. The idea and the `yield return` stay the same.
- **If orders are added while a loop runs**, pages can shift, and an order may appear twice or be missed. Real services solve this with a cursor instead of a page number.
- **The service is simulated.**

## 8. Alternatives

| Approach | Difference |
|---|---|
| Return a `List<T>` | The simplest choice for small data. Everything is loaded at once. |
| `yield return` | The normal way to write an iterator in C#. |
| `IAsyncEnumerable<T>` | The same pattern for data that arrives asynchronously. |
| Visitor | Iterator decides **how to walk** through the elements. Visitor decides **what to do** with each kind of element. |
| Composite | Often used together: an iterator can walk through a tree. |

**You have already used it.** In this repository's Composite example, `ToInvoiceLines` uses `yield return` to walk through a tree of products.

## 9. Key Takeaways

- `IEnumerable<T>` = you can loop over it. `IEnumerator<T>` = the position of one loop.
- `foreach` is only `MoveNext` and `Current`.
- `yield return` lets the **compiler** write the iterator.
- Iterators are **lazy**: no work before it is needed.
- **Every loop starts again**, and does the work again.
- In real code use `yield`. Write one by hand only to learn, or for special needs.

## References

- *Design Patterns: Elements of Reusable Object-Oriented Software*, Gamma, Helm, Johnson, Vlissides
- [Refactoring.Guru: Iterator](https://refactoring.guru/design-patterns/iterator)
- [Microsoft Learn: Iterators](https://learn.microsoft.com/dotnet/csharp/iterators)
- [Microsoft Learn: `yield`](https://learn.microsoft.com/dotnet/csharp/language-reference/statements/yield)
