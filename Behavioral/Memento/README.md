# Memento Pattern

> A C# / .NET example of a product page editor with saved versions: the page can save its complete state and return to it later, and no other class can look inside what was saved.

## 1. Intent

Save the internal state of an object so that it can be **restored later**, without showing that state to anyone else.

It works like a save point in a game. You save, try something, and go back if it went wrong. You do not need to know what is in the save file.

> **Note:** Here the object with the state is `ProductPage` (the *originator*). It creates an `IPageSnapshot` (the *memento*), and `VersionHistory` keeps the snapshots (the *caretaker*).

## 2. Problem

A shop employee changes a product page for a sale and wants the old page back afterwards. The first version saves the fields from the outside:

```csharp
// Before the sale
var oldTitle = page.Title;
var oldPrice = page.Price;
var oldTags = page.Tags;              // the same list, not a copy!

// After the sale
page.Title = oldTitle;
page.Price = oldPrice;
page.Tags = oldTags;                  // still contains the "sale" tag
```

- **The list is not saved.** `oldTags` points to the same list as the page, so the sale tag is in both.
- **Everything must be public**, including setters, or the old values cannot be put back.
- **A new field is easily forgotten** in one of the two places.
- **Calculating the old price does not work either.** 90% off 19.99 is 1.999, rounded to `2.00`. Going back gives `20.00`.

| Change request | Without a memento |
|---|---|
| Keep more than one version | A set of variables for each version |
| Add a field to the page | Edit every place that saves or restores |
| Keep the setters private | Impossible |

## 3. Real-World Scenario

An online store lets its staff edit product pages. Before a sale they save the normal page, and during the sale the page has another title, price and tags. When the sale ends, they restore the normal version. When it starts again, they go forward to the sale version.

## 4. Implementation

**The memento, seen from outside.** Nothing but a short text for the list of versions:

```csharp
public interface IPageSnapshot
{
    string Summary { get; }
}
```

**The originator.** The page saves and restores itself. The real snapshot is a **private class inside the page**:

```csharp
public sealed class ProductPage
{
    private readonly List<string> _tags = [];

    public string Title { get; private set; }
    public decimal Price { get; private set; }

    public IPageSnapshot CreateSnapshot() => new Snapshot(this, Title, Price, [.. _tags]);     // copies the list

    public void Restore(IPageSnapshot snapshot)
    {
        ArgumentNullException.ThrowIfNull(snapshot);

        if (snapshot is not Snapshot saved || saved.Page != this)
            throw new ArgumentException("This snapshot was not made by this page.", nameof(snapshot));

        Title = saved.Title;
        Price = saved.Price;
        _tags.Clear();
        _tags.AddRange(saved.Tags);
    }

    private sealed class Snapshot(ProductPage page, string title, decimal price, string[] tags) : IPageSnapshot
    {
        // ...read-only properties and the summary
    }
}
```

**The caretaker.** It stores snapshots and knows when to use them, but not what is in them:

```csharp
public sealed class VersionHistory
{
    private readonly List<SavedVersion> _versions = [];
    private readonly ProductPage _page;

    public SavedVersion Save(string note)
    {
        ArgumentException.ThrowIfNullOrWhiteSpace(note);

        var version = new SavedVersion(_versions.Count + 1, note, _page.CreateSnapshot());
        _versions.Add(version);

        return version;
    }

    public void Restore(int number)
    {
        var version = _versions.Find(version => version.Number == number)
            ?? throw new KeyNotFoundException($"There is no version {number}.");

        _page.Restore(version.Snapshot);
    }
}
```

**Using it:**

```csharp
history.Save("Normal page");

page.Rename("SALE! Blue T-Shirt");
page.ApplySale(percentOff: 90m);

history.Restore(1);                    // title, price and tags are back
```

### Project Structure

```text
Memento/
├── Memento/                           # console app
│   ├── Pages/           ProductPage, IPageSnapshot
│   ├── Versions/        VersionHistory, SavedVersion
│   └── Program.cs
├── Memento.Tests/                     # xUnit tests, hand-written fakes (no mocking library)
│   ├── Pages/           ProductPageTests
│   ├── Versions/        VersionHistoryTests
│   └── Fakes/           FakeSnapshot, CultureScope
└── README.md
```

`Memento` references the repository's `Shared` project (for `DemoConsole`), so it builds inside the repository, not on its own.

### Running

```bash
dotnet run --project Behavioral/Memento/Memento
dotnet test Behavioral/Memento/Memento.Tests
```

The demo waits for **Enter** at the end. It saves a page, changes it for a sale, and then moves between the two versions. Expected output:

<details>
<summary>Expected output (click to expand)</summary>

```text
╔═══════════════════════════════════════════════╗
║  Memento Pattern: Versions of a Product Page  ║
╚═══════════════════════════════════════════════╝

▶ Save, prepare a sale, save again
────────────────────────────────────────
  ✔  The normal page
  Title           : Blue T-Shirt
  Price           : 19.99
  Tags            : cotton

  ✔  The sale page
  Title           : SALE! Blue T-Shirt
  Price           : 2.00
  Tags            : cotton, sale

▶ Saved versions
────────────────────────────────────────
  Version  Note         Summary
  ---------------------------------------------------------
  1        Normal page  Blue T-Shirt, 19.99, tags: 1
  2        Summer sale  SALE! Blue T-Shirt, 2.00, tags: 2

▶ The sale is over, and starts again
────────────────────────────────────────
  ✔  Back to version 1
  Title           : Blue T-Shirt
  Price           : 19.99
  Tags            : cotton

  ℹ  2.00 is 10% of 20.00, not of 19.99. Calculating backwards would give the wrong price.

  ✔  Forward to version 2
  Title           : SALE! Blue T-Shirt
  Price           : 2.00
  Tags            : cotton, sale


Press Enter to exit...
```

</details>

## 5. How It Works

```mermaid
classDiagram
    class ProductPage {
        +Title string
        +Price decimal
        +Tags string[]
        +Rename(title)
        +AddTag(tag)
        +ApplySale(percentOff)
        +CreateSnapshot() IPageSnapshot
        +Restore(snapshot)
    }
    class IPageSnapshot {
        <<interface>>
        +Summary string
    }
    class Snapshot {
        <<private, inside ProductPage>>
        +Page ProductPage
        +Title string
        +Price decimal
        +Tags string[]
    }
    class VersionHistory {
        +Versions SavedVersion[]
        +Save(note) SavedVersion
        +Restore(number)
    }
    class SavedVersion {
        +Number int
        +Note string
        +Snapshot IPageSnapshot
    }

    ProductPage ..> Snapshot : creates and reads
    IPageSnapshot <|.. Snapshot
    VersionHistory --> ProductPage
    VersionHistory *-- "many" SavedVersion
    SavedVersion o-- IPageSnapshot
```

| Participant | Responsibility |
|---|---|
| `ProductPage` (originator) | Creates snapshots of itself and restores them. The only class that can read one. |
| `IPageSnapshot` (memento, public side) | Can be kept and passed around. Shows only a summary. |
| `Snapshot` (memento, private side) | Holds the saved values. Never changes. |
| `VersionHistory` (caretaker) | Decides when to save and what to restore. Numbers the versions. |
| `SavedVersion` | One entry in the list: number, note and snapshot. |

**Flow**

```mermaid
sequenceDiagram
    participant Program
    participant History as VersionHistory
    participant Page as ProductPage

    Program->>History: Save("Normal page")
    History->>Page: CreateSnapshot()
    Page-->>History: snapshot (sealed box)
    Note over History: stores it as version 1
    Program->>Page: ApplySale(90)
    Program->>History: Restore(1)
    History->>Page: Restore(snapshot)
    Note over Page: opens the box,<br/>takes the values back
```

1. The history asks the page for a snapshot and stores it.
2. The page is edited as often as needed. The snapshot does not change.
3. To go back, the history gives the page its own snapshot.
4. The page checks that the snapshot is its own, and copies the values back.

**Design choices worth noting**

- **A private class behind a public interface.** Others can hold an `IPageSnapshot`, but only `ProductPage` can see the values. C# allows this because a class can use its own private nested classes.
- **The tag list is copied twice**: when saving *and* when restoring. Without the first copy, editing the page changes the snapshot. Without the second, editing the page **after a restore** does.
- **A snapshot belongs to one page.** Restoring the snapshot of a cap on a T-shirt page is rejected.
- **The check comes before any change**, so a rejected snapshot leaves the page as it was.
- **Restoring does not delete later versions.** That is why the demo can go forward to the sale again.
- **Restoring does not calculate.** It puts back what was saved, so rounding cannot cause errors.

**Testing** uses xUnit with hand-written fakes. 19 test cases (each `[InlineData]` row counts). The tests were also checked by putting 22 defects into the code, one at a time: each one turned a test red.

| Area | Scenarios covered |
|---|---|
| Snapshots | Everything is restored, the same snapshot works twice even after more edits, saving changes nothing |
| Wrong snapshots | From another page, made by another class, null; the page stays the same |
| Versions | Numbers and notes, going back and forward, saving after a restore, unknown numbers |
| Editing | Sale prices and rounding, invalid percentages, blank text, negative price |
| Summary | Shows the saved values, not the current ones, in every culture |

## 6. When to Use It

- Users need to go back to an **earlier version**: documents, drafts, settings, game saves.
- An action is **hard or impossible to reverse** by calculation: rounding, sorting, replacing text.
- You want to **try something and roll back** if it fails.
- The state should stay **private**.

Skip it when:

- The object is **immutable**. Just keep the old object; it *is* the snapshot.
- The state is **very large** and saved often. Save only the changes, or use **Command**.
- The change reaches **outside the object**, such as a payment. A snapshot cannot take that back.
- The versions must survive a restart. Then you need a **database**.

**Common pitfalls**

1. **Saving a reference instead of a copy** of a list. The "old" version changes with the page.
2. **A mutable or public snapshot**, which other code can read and change.
3. **A new field that is not added to the snapshot.** It is silently not restored.
4. **Unlimited versions**, which fill the memory.
5. **Restoring without a warning**: changes that were not saved are lost.

## 7. Pros and Cons

**Pros**

- **Exact:** the object is as it was, whatever happened in between.
- **Private data stays private.**
- **Simple:** no undo code for each action.
- **Jump to any version**, not only one step back.

**Cons**

- Every snapshot stores the **whole** state, even if one letter changed.
- The save and restore code must be updated for each new field.
- It says what the page **was**, not what somebody **did**.

**Known limits**

- **Unsaved changes are lost on restore.** The demo does not warn. A real editor would save them first or ask.
- **Versions are kept in memory**, without a maximum.
- **A snapshot keeps a reference to its page**, so the page stays in memory as long as the snapshot does.
- **Not thread-safe.**

## 8. Alternatives

| Approach | Difference |
|---|---|
| Command | Remembers the **action** and reverses it. See below. |
| Prototype | Makes a copy to **use as a new object**. A memento is a copy to **go back to**, and cannot be used by itself. |
| Immutable record with `with` | Every change creates a new object, so all old versions exist automatically. An excellent choice if the class can be immutable. |
| State | Changes **behavior** through state objects. Memento only **stores data**. |
| Saving as JSON | Survives a restart, but the data is readable and must be public or specially marked. |

**Command or Memento for undo?** Compare this project with the Command example in this repository:

| | Command (`CommandHistory`) | Memento (`VersionHistory`) |
|---|---|---|
| Stores | What was **done** | How it **was** |
| Going back | Runs the opposite action | Puts the old values back |
| Work for a new **action** | Write its undo | Nothing |
| Work for a new **field** | Usually nothing | Add it to the snapshot |
| Memory | Small | The whole state each time |
| Best for | Many small steps | Versions, and actions that cannot be reversed |

> **Command remembers the action. Memento remembers the result.**

## 9. Key Takeaways

- The object **saves and restores itself**.
- Everyone else sees a **closed box**.
- **Copy** lists when saving and when restoring.
- The caretaker decides **when**; the originator knows **what**.
- Choose it when reversing an action is **hard or inexact**.
- If the object is immutable, you **already have** snapshots.

## References

- *Design Patterns: Elements of Reusable Object-Oriented Software*, Gamma, Helm, Johnson, Vlissides
- [Refactoring.Guru: Memento](https://refactoring.guru/design-patterns/memento)
- [Microsoft Learn: Nested types](https://learn.microsoft.com/dotnet/csharp/programming-guide/classes-and-structs/nested-types)
