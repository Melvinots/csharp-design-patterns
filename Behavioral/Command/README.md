# Command Pattern

> A C# / .NET example of a shopping cart with undo and redo: every action of the customer is stored as an object that knows how to run and how to reverse itself.

## 1. Intent

Turn a request into an **object**. You can then store it, pass it around, run it later, and undo it.

A normal method call such as `cart.Add("Socks", 2)` happens and is gone. A command is the same call, written on a note: you can keep the note, put it in a list, or read it again later.

> **Note:** Here the command is `ICartCommand`. `CommandHistory` runs commands and remembers them (the *invoker*), and `ShoppingCart` does the real work (the *receiver*).

## 2. Problem

The shop wants an **Undo** button in the cart. The page calls the cart directly:

```csharp
void OnAddClicked() => cart.Add("Socks", 2);
void OnRemoveClicked() => cart.Remove("T-Shirt", 1);
void OnClearClicked() { /* remove everything */ }

void OnUndoClicked()
{
    if (lastAction == "add") cart.Remove(lastProduct, lastQuantity);
    else if (lastAction == "remove") cart.Add(lastProduct, lastQuantity);
    else if (lastAction == "clear") { /* put back... what was in it? */ }
}
```

- **Only the last action can be undone**, because there is one set of `last...` variables.
- **Every new action needs another branch**, far away from the code that performs it.
- **Each action needs different data to be undone.** Emptying the cart needs a whole list, which does not fit in `lastProduct`.
- **Redo** needs all of this a second time.

| Change request | Without a command |
|---|---|
| Undo more than one step | Rewrite how actions are remembered |
| Add an "apply gift wrap" action | Edit the page, the undo code and the redo code |
| Show "Undo: Remove T-Shirt" on the button | Another chain of `if`s |

## 3. Real-World Scenario

A customer fills a cart in an online store, empties it by accident, and wants it back. The cart supports three actions, and each needs something different to be undone:

| Action | To undo it | What must be remembered |
|---|---|---|
| Add 2 socks | Remove 2 socks | Nothing extra |
| Remove the T-shirt | Add it again | How many there were |
| Empty the cart | Add everything again | All products and quantities |

## 4. Implementation

**The command.** Two methods, and a text for the button:

```csharp
public interface ICartCommand
{
    string Description { get; }
    void Execute();
    void Undo();
}
```

**A concrete command.** It remembers what its own undo needs:

```csharp
public sealed class RemoveProductCommand(ShoppingCart cart, string product) : ICartCommand
{
    private int _removedQuantity;

    public string Description => $"Remove {product}";

    public void Execute()
    {
        var quantity = cart.GetQuantity(product);

        if (quantity == 0)
            throw new InvalidOperationException($"There is no {product} in the cart.");

        cart.Remove(product, quantity);
        _removedQuantity = quantity;
    }

    public void Undo() => cart.Add(product, _removedQuantity);
}
```

**The invoker.** Two stacks are enough for undo and redo:

```csharp
public sealed class CommandHistory
{
    private readonly Stack<ICartCommand> _done = new();
    private readonly Stack<ICartCommand> _undone = new();

    public void Execute(ICartCommand command)
    {
        ArgumentNullException.ThrowIfNull(command);

        command.Execute();      // first, so a command that fails is never remembered

        _done.Push(command);
        _undone.Clear();        // after a new action, the undone ones no longer fit
    }

    public void Undo()
    {
        if (!_done.TryPeek(out var command))
            throw new InvalidOperationException("There is nothing to undo.");

        command.Undo();
        _undone.Push(_done.Pop());
    }

    // Redo does the same in the other direction
}
```

**Using it:**

```csharp
var cart = new ShoppingCart();
var history = new CommandHistory();

history.Execute(new AddItemCommand(cart, "Socks", 2));
history.Execute(new ClearCartCommand(cart));
history.Undo();                                         // the socks are back
```

### Project Structure

```text
Command/
├── Command/                           # console app
│   ├── Carts/           ShoppingCart
│   ├── Commands/        ICartCommand, AddItemCommand, RemoveProductCommand,
│   │                    ClearCartCommand, CommandHistory
│   └── Program.cs
├── Command.Tests/                     # xUnit tests, hand-written fakes (no mocking library)
│   ├── Carts/           ShoppingCartTests
│   ├── Commands/        CommandHistoryTests, CartCommandTests
│   └── Fakes/           FakeCommand
└── README.md
```

`Command` references the repository's `Shared` project (for `DemoConsole`), so it builds inside the repository, not on its own.

### Running

```bash
dotnet run --project Behavioral/Command/Command
dotnet test Behavioral/Command/Command.Tests
```

The demo waits for **Enter** at the end. It fills a cart, empties it, and then goes back and forth with undo and redo. Expected output:

<details>
<summary>Expected output (click to expand)</summary>

```text
╔══════════════════════════════════════════════╗
║  Command Pattern: A Shopping Cart with Undo  ║
╚══════════════════════════════════════════════╝

▶ Three actions
────────────────────────────────────────
  ✔  Add 1 x T-Shirt
  Cart            : 1 x T-Shirt

  ✔  Add 2 x Socks
  Cart            : 2 x Socks, 1 x T-Shirt

  ✔  Empty the cart
  Cart            : (empty)

▶ Emptying the cart was a mistake
────────────────────────────────────────
  ✔  Undo: Empty the cart
  Cart            : 2 x Socks, 1 x T-Shirt

  ✔  Undo: Add 2 x Socks
  Cart            : 1 x T-Shirt

  ✔  Redo: Add 2 x Socks
  Cart            : 2 x Socks, 1 x T-Shirt

▶ A new action clears the redo list
────────────────────────────────────────
  ✔  Undo: Add 2 x Socks
  Cart            : 1 x T-Shirt

  ✔  Remove T-Shirt
  Cart            : (empty)

  Can redo?       : No
  ✔  Undo: Remove T-Shirt
  Cart            : 1 x T-Shirt


Press Enter to exit...
```

</details>

## 5. How It Works

```mermaid
classDiagram
    class CommandHistory {
        -Stack~ICartCommand~ _done
        -Stack~ICartCommand~ _undone
        +NextUndo string
        +NextRedo string
        +Execute(command)
        +Undo()
        +Redo()
    }
    class ICartCommand {
        <<interface>>
        +Description string
        +Execute()
        +Undo()
    }
    class AddItemCommand
    class RemoveProductCommand {
        -int _removedQuantity
    }
    class ClearCartCommand {
        -_removedItems
    }
    class ShoppingCart {
        +Items
        +GetQuantity(product) int
        +Add(product, quantity)
        +Remove(product, quantity)
    }

    CommandHistory o-- "many" ICartCommand : runs and remembers
    ICartCommand <|.. AddItemCommand
    ICartCommand <|.. RemoveProductCommand
    ICartCommand <|.. ClearCartCommand
    AddItemCommand --> ShoppingCart
    RemoveProductCommand --> ShoppingCart
    ClearCartCommand --> ShoppingCart
```

| Participant | Responsibility |
|---|---|
| `ICartCommand` (command) | What every action can do: run and reverse itself. |
| `AddItemCommand`, `RemoveProductCommand`, `ClearCartCommand` (concrete commands) | Know which cart methods to call, and remember what their undo needs. |
| `CommandHistory` (invoker) | Runs commands and keeps them in order. Does not know there is a cart. |
| `ShoppingCart` (receiver) | Does the real work. Knows nothing about commands. |
| `Program` (client) | Creates the commands and gives them to the history. |

**How the two stacks move**

A stack works like a pile of plates: the last one you put on is the first one you take off.

| Step | Done | Undone | Cart |
|---|---|---|---|
| Add T-Shirt | Shirt | | Shirt |
| Add Socks | Shirt, Socks | | Socks, Shirt |
| Undo | Shirt | Socks | Shirt |
| Redo | Shirt, Socks | | Socks, Shirt |
| Undo | Shirt | Socks | Shirt |
| Remove T-Shirt (new) | Shirt, Remove | *cleared* | (empty) |

**Flow**

```mermaid
sequenceDiagram
    participant Program
    participant History as CommandHistory
    participant Command as RemoveProductCommand
    participant Cart as ShoppingCart

    Program->>History: Execute(command)
    History->>Command: Execute()
    Command->>Cart: GetQuantity("T-Shirt")
    Cart-->>Command: 1
    Command->>Cart: Remove("T-Shirt", 1)
    Note over Command: remembers 1
    Program->>History: Undo()
    History->>Command: Undo()
    Command->>Cart: Add("T-Shirt", 1)
```

**Design choices worth noting**

- **Each command remembers only what it needs.** `AddItemCommand` stores nothing extra. `ClearCartCommand` stores a copy of the list.
- **`ClearCartCommand` copies the items** (`ToArray`). `cart.Items` is a live view: without the copy, the list would be empty by the time of the undo.
- **A command that fails is never remembered.** Otherwise the customer could undo something that never happened.
- **A failed undo stays on the stack**, so it can be tried again.
- **A new action clears the redo list.** Text editors do the same. The undone actions were made for a cart that no longer exists.
- **Creating a command does nothing.** Only `Execute` changes the cart. That is what makes it possible to store commands and run them later.
- **The cart sorts its products by name**, so it looks exactly the same after an undo.

**Testing** uses xUnit with hand-written fakes. 24 test cases (each `[InlineData]` or `[MemberData]` row counts). The tests were also checked by putting 19 defects into the code, one at a time: each one turned a test red.

| Area | Scenarios covered |
|---|---|
| History, with fake commands | Order of undo and redo, descriptions, a new command clears redo, nothing to undo or redo |
| Failures | A failed command is not remembered, a failed undo or redo can be tried again |
| Every command | Undo restores the exact cart, and the command can run again after it |
| Each command | What it does, a missing product, creating it does nothing |
| Cart | Removing some, all or too many pieces, invalid input |

The rule "undo restores the exact cart" runs against every command in one list. A new command joins it with one line.

## 6. When to Use It

- You need **undo and redo**.
- Actions must be **stored and run later**: queues, scheduled jobs, retries.
- You want a **log** of what was done.
- The same action can be started from **several places**: a button, a menu and a shortcut.

Skip it when:

- You only want to **call a method**. Call it.
- Nothing is stored, queued or undone. A class per action is then only extra code.
- An action **cannot be reversed**, such as a sent email. You can still use a command for it, but do not promise an undo.

**Common pitfalls**

1. **Remembering the command before it has succeeded.**
2. **Changing the receiver without a command.** The history does not know, and a later undo may fail or give a wrong result.
3. **Using one command object twice.** Its remembered data is overwritten. Create a new one for each action.
4. **Business rules inside commands.** They belong in the receiver, or other callers will bypass them.
5. **A history that never ends.** In a long-running app, limit its size.

## 7. Pros and Cons

**Pros**

- **Undo and redo of any length**, with a small and general history class.
- **A new action is one new class.** The history does not change.
- **Doing and undoing are written side by side**, so they are easy to compare.
- **Actions can be stored, logged and queued.**

**Cons**

- One class for every action.
- Undo must be written and tested for each command.
- Remembered data takes memory.

**Known limits**

- **The history lives in memory** and is gone when the app closes.
- **There is no size limit.**
- **The cart can still be changed directly**, without the history knowing.
- **Not thread-safe.**

## 8. Alternatives

| Approach | Difference |
|---|---|
| Direct method call | Right for most code. It cannot be stored or undone. |
| `Action` (a function in a variable) | A command without a class. Good for "run later". For undo you need two of them, and a description. |
| Memento | Saves the **state** of the object and puts it back. Command saves the **action** and reverses it. Memento is simpler when an action is hard to reverse, but uses more memory. |
| Strategy | Also puts behavior in an object, but answers "**how** should this be done?". Command answers "**what** should be done?" |
| Observer | Announces that something **has happened**. A command asks for something **to happen**. |
| Chain of Responsibility | Looks for someone to handle a request. A command already knows its receiver. |

**Where you will meet it:** the `ICommand` interface in WPF and MAUI buttons, background job queues, and the command classes in many ASP.NET Core projects (CQRS, for example with MediatR). Those usually have no undo: they use only the "request as an object" half of the pattern.

## 9. Key Takeaways

- A command is a **method call turned into an object**.
- Each command knows how to **run** and **reverse** itself, and remembers what it needs for that.
- The invoker **stores** commands but does not know what they do.
- **Run first, remember second.**
- A new action **clears the redo list**.
- Command remembers the **action**. Memento remembers the **state**.

## References

- *Design Patterns: Elements of Reusable Object-Oriented Software*, Gamma, Helm, Johnson, Vlissides
- [Refactoring.Guru: Command](https://refactoring.guru/design-patterns/command)
- [Microsoft Learn: `Stack<T>`](https://learn.microsoft.com/dotnet/api/system.collections.generic.stack-1)
- [Microsoft Learn: `ICommand`](https://learn.microsoft.com/dotnet/api/system.windows.input.icommand)
