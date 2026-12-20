# Composite Pattern

> A C# / .NET example of letting checkout treat one product and a kit of kits the same way: both share one interface, and each kit works out its price, weight and invoice by asking its own children.

## 1. Intent

Compose objects into tree structures that represent part-whole hierarchies, and let clients treat individual objects and groups of objects **uniformly**.

> **Note:** This project uses a **safe composite**: `Add` exists only on `Bundle`, not on the shared interface, so you cannot give a product children by mistake. The GoF book also describes a *transparent composite* that puts `Add` on the interface. See [Alternatives](#8-alternatives).

## 2. Problem

A shop sells products and **kits** (a kit holds products and other kits). Kits nest to any depth, and a kit's discount applies to everything inside it. The cart is a `List<object>`, so every operation has to check what each item is:

```csharp
foreach (var item in cart)
{
    if (item is Product p)
        total += p.Price;
    else if (item is Bundle b)
    {
        // ...a loop for the children, and one more nested `if` for each extra level of kit
    }
}
```

This already went wrong in three ways:

- **Every method stops at a different, fixed depth.** The total handles a kit inside a kit, the weight ignores kits inside kits, and the printout shows a nested kit's name but not its contents. Anything deeper is silently ignored.
- **An inner kit's own discount is silently dropped.**
- **A new kind of item is ignored without any error**, because there is no `else`. A subscription would simply vanish from the total.

| Change request | Without a composite |
|---|---|
| Kits nest to any depth | `if` chains cannot express "any depth"; every method needs rewriting |
| Inner kits have their own discount | Rewrite the price method (and the bug above is already live) |
| New operations (stock, invoice lines, shipping fee) | One more copy of the traversal per operation |
| New item type (`Subscription`) | Edit every method, and forgetting one fails silently |
| Treat "one pen" and "the whole kit" the same | Impossible: callers must check the type |

## 3. Real-World Scenario

An online store sells loose products and kits. A "Back-to-School Kit" contains a "Stationery Kit", which contains pens and notebooks. Each kit has its own discount, applied to its whole contents. Checkout must price, weigh and print an invoice for a cart item without caring whether it is a single product or a kit of kits. Marketing keeps inventing deeper kits, and subscriptions (a monthly price and no weight) arrive next quarter.

## 4. Implementation

**The component.** The only type checkout needs. Shaped by what checkout asks of *any* cart item:

```csharp
public interface ICartItem
{
    string Name { get; }
    decimal GetPrice();                              // after discounts
    decimal GetWeightKg();                           // discounts never change it
    IEnumerable<InvoiceLine> ToInvoiceLines();       // parent before children, Depth relative to this item
}
```

**The leaves.** `Product` returns its own price and weight. `Subscription` returns a monthly price and **zero weight**. Neither knows about bundles.

**The composite.** `Bundle` holds children and asks each of them. It never checks their type:

```csharp
public void Add(ICartItem item)
{
    ArgumentNullException.ThrowIfNull(item);

    if (item is Bundle candidate && ContainsBundle(candidate, this))     // would recurse forever
        throw new InvalidOperationException("A bundle cannot contain itself or one of its ancestors (cycle).");

    _items.Add(item);
}

public decimal GetPrice()
{
    decimal subtotal = 0m;
    foreach (var item in _items) subtotal += item.GetPrice();            // leaf or kit: it does not matter

    return decimal.Round(subtotal * (1m - DiscountPercent / 100m), 2, MidpointRounding.AwayFromZero);
}

public IEnumerable<InvoiceLine> ToInvoiceLines()
{
    yield return new InvoiceLine(Depth: 0, Name: Name, Amount: GetPrice());

    foreach (var item in _items)
        foreach (var line in item.ToInvoiceLines())
            yield return line with { Depth = line.Depth + 1 };          // child describes itself, parent shifts by one
}
```

**The client.** One call works for a pen or a kit of kits:

```csharp
var kit = Kit("Back-to-School Kit", 18m,
    Kit("Stationery Kit", 10m,
        new Product("Pencil", 6m, 0.05m),
        new Product("Notebook", 4m, 0.5m)));

kit.GetPrice();      // 7.38   = (6 + 4) x 0.90 = 9.00, then 9.00 x 0.82
```

### Project Structure

```text
Composite/
├── Composite/                         # console app
│   ├── Interfaces/  ICartItem
│   ├── Items/       Product, Subscription, Bundle
│   ├── Models/      InvoiceLine
│   └── Program.cs
├── Composite.Tests/                   # xUnit tests
│   ├── Items/       ProductTests, SubscriptionTests, BundlePricingTests, BundleStructureTests, BundleInvoiceTests
│   └── Fakes/       FakeCartItem, FakeSectionItem
└── README.md
```

`Composite` references the repository's `Shared` project (for `DemoConsole`), so it builds inside the repository, not on its own.

### Running

```bash
dotnet run --project Structural/Composite/Composite
dotnet test Structural/Composite/Composite.Tests
```

The demo waits for **Enter** at the end. Expected output:

```text
╔════════════════════════════════════════╗
║  Composite Pattern: Cart Bundles Demo  ║
╚════════════════════════════════════════╝

▶ A single product
────────────────────────────────────────
  Name            : Pencil
  Price           : 6.00
  Weight          : 0.05 kg
  Invoice line  Amount  
  ----------------------
  Pencil        6.00    

▶ A simple bundle (10% off)
────────────────────────────────────────
  Name            : Office Kit
  Price           : 135.00
  Weight          : 0.60 kg
  Invoice line  Amount  
  ----------------------
  Office Kit    135.00  
    Notebook    100.00  
    Pen         50.00   

▶ A kit of kits with nested discounts (10% inside 18%)
────────────────────────────────────────
  Name            : Back-to-School Kit
  Price           : 7.38
  Weight          : 0.55 kg
  Invoice line        Amount  
  ----------------------------
  Back-to-School Kit  7.38    
    Stationery Kit    9.00    
      Pencil          6.00    
      Notebook        4.00    

▶ A subscription inside a kit (it has no weight)
────────────────────────────────────────
  Name            : Developer Starter Kit
  Price           : 2185.00
  Weight          : 1.00 kg
  Invoice line               Amount   
  ------------------------------------
  Developer Starter Kit      2185.00  
    Keyboard                 1500.00  
    Mouse                    500.00   
    Cloud Service (monthly)  300.00   

▶ Cycle protection
────────────────────────────────────────
  ✘  Rejected: A bundle cannot contain itself or one of its ancestors (cycle).
  ℹ  Without this check, GetPrice() would recurse forever.

Press Enter to exit...
```

## 5. How It Works

```mermaid
classDiagram
    class ICartItem {
        <<interface>>
        +Name string
        +GetPrice() decimal
        +GetWeightKg() decimal
        +ToInvoiceLines() InvoiceLine
    }
    class Product {
        +GetPrice() decimal
        +GetWeightKg() decimal
    }
    class Subscription {
        +GetPrice() decimal
        +GetWeightKg() decimal
    }
    class Bundle {
        +DiscountPercent decimal
        +Items IReadOnlyList~ICartItem~
        +Add(item)
        +GetPrice() decimal
        +GetWeightKg() decimal
    }

    ICartItem <|.. Product
    ICartItem <|.. Subscription
    ICartItem <|.. Bundle
    Bundle o-- ICartItem : children (0..n)
```

| Participant | Responsibility |
|---|---|
| `ICartItem` (component) | What every cart item can do. The only type the client sees. |
| `Product`, `Subscription` (leaves) | Answer for themselves. Have no children. |
| `Bundle` (composite) | Holds children, answers by asking them, applies its own discount. |
| `InvoiceLine` | One printed line: depth, name, amount. |
| `Program` (client) | Prices, weighs and lists any item without knowing what it is. |

**Flow**

1. The client calls `GetPrice()` on the kit.
2. The kit calls `GetPrice()` on each child. A child may be a product or another kit, and the kit does not know which.
3. A leaf returns its own price. A kit does the same step for its own children, so the recursion walks the whole tree.
4. Each kit sums what it received, applies **its own** discount, and rounds to 2 decimals before handing the result up.
5. The client receives one number. `GetWeightKg()` works the same way without the discount, and `ToInvoiceLines()` lists the tree.

**Design choices worth noting**

- **The recursion lives in the composite.** `Bundle` and the client never check `is Product` or `is Bundle` to price or weigh anything. A new item type is one new class, and `Subscription` was added without touching `Bundle` or checkout.
- **Invoice lines are relative.** Every item describes its lines starting at depth 0, and the parent only adds 1 to what it receives. That works for any `ICartItem`, including a composite that is not a `Bundle`. (Special-casing `Bundle` and overwriting the depth of everything else flattens such a composite. A test covers it.)
- **Rounding policy:** each bundle rounds its own price to 2 decimals, half away from zero, so a nested bundle hands a **rounded** price to its parent. Two inner kits of 1.005 each give 1.01 + 1.01 = 2.02, not 2.01. Banker's rounding would give 1.00 for 1.005.
- **Weight is never discounted.**
- **Safe composite.** Only `Bundle` has `Add`, and the children are exposed through `AsReadOnly()`. A caller cannot cast the property to `IList` and add children behind the cycle check.
- **Cycle protection at `Add`.** A bundle that is, or contains, the target is rejected, so `GetPrice()` can never recurse forever. A rejected `Add` leaves the bundle unchanged.
- **A tree, not a graph with cycles.** The same product, or the same kit, may sit in two parents. It is counted once per parent.
- **Leaves are immutable** and validate in the constructor: non-empty name, price and weight at least 0, discount between 0 and 100.
- **`Bundle` depends only on `ICartItem`.** A test-only `FakeCartItem` works inside a bundle.

**Testing** uses xUnit with small hand-written fakes. 40 test cases (each `[InlineData]` row counts). Every rule below was mutation-checked: the defect was put back into the code (22 of them) and the matching test turned red.

| Area | Scenarios covered |
|---|---|
| Leaves | Own price and weight returned, free and weightless item allowed, empty name, negative price, negative weight, one invoice line at depth 0 |
| Pricing | Sum and discount, nested discounts (7.38), 100% discount, empty bundle, 500 levels deep, any `ICartItem`, rounding half away from zero, rounding at every bundle boundary |
| Structure | Self-add and ancestor rejected, rejected `Add` leaves the bundle unchanged, shared product and shared bundle allowed, null child, discount range and boundaries, empty name, children cannot be changed through the returned list |
| Invoice | Depth and order, empty bundle, composites that are not a `Bundle` keep their depth, 500 levels deep |

## 6. When to Use It

- The data is a **part-whole hierarchy**: groups that contain groups (kits, menus, folders, org charts, permission groups).
- Clients should treat **one item and a group the same way**.
- The **depth is not fixed**, or may grow.
- You want one place for the recursion, instead of a type-check chain in every operation.

Skip it when:

- The structure is a **flat list**. A `List<T>` and `Sum` is enough.
- The depth is **fixed and tiny** (exactly two levels). Two plain types may be clearer.
- Leaves and groups have **different operations** that callers must tell apart.
- The data is a **graph** with cycles or heavily shared nodes.
- The data lives in a database and **a recursive query** answers it better than loading every node.

**Common pitfalls**

1. **Type checks inside the composite or the client** (`is Product`), which bring back the problem the pattern removes.
2. **No cycle guard.** A cycle is a stack overflow that cannot be caught.
3. **Exposing a mutable child list**, so callers bypass the checks in `Add`.
4. **Business rules in the client** (pricing in a `CartService`) instead of in the tree.
5. **An unspecified rounding policy.** Rounding per level and rounding once can differ by a cent.
6. **Leaves that implement `Add` by throwing**, when the safe form avoids it.
7. **Adding a `Parent` pointer "just in case".** It creates a second way to get cycles and forbids sharing a child.

## 7. Pros and Cons

**Pros**

- **Uniform:** clients treat a product and a kit of kits identically.
- **Any depth:** no code changes when kits nest deeper.
- **Open for new leaves:** a new item type is one class (`Subscription`).
- **Single responsibility:** each class answers only for itself.
- **Testable:** a test double can stand in for any child.

**Cons**

- A new **operation** means a new method on the interface and on every class. (The Visitor pattern attacks this.)
- The design can be **too general**: the interface only offers what every item can do.
- Recursion hides cost: pricing walks the whole subtree on every call.

**Known limits**

- **Recursion depth.** In a test on a 1 MB stack (the Windows main-thread default), 2,000 nested levels worked and 5,000 overflowed. A stack overflow kills the process. Carts are shallow, but cap the depth or walk iteratively for user-supplied trees.
- **The cycle check only follows `Bundle`.** A cycle through some other kind of composite would not be detected.
- **Not thread-safe while building.** Build the tree once, then share it read-only.
- **A shared child is counted per parent**, in both the price and the invoice.
- **Invoice child lines show the child's own price, before the parent kit's discount**, so the lines under a kit do not add up to the kit's line.
- **Only bundles round.** A `Product` returns its price as given (a price of 1.005 stays 1.005 on its own), and prices are not limited to 2 decimals.
- **A `Subscription` price is added to one-off prices.** The total is a first payment, not a pure monthly or one-time figure.
- **Invoice lines cost O(items x depth)**, because each level re-wraps its children's lines. Fine for carts.
- **The demo formats numbers with the current culture** (`F2`), so a comma-decimal machine prints `7,38`.

## 8. Alternatives

| Approach | Difference |
|---|---|
| Flat `List<T>` + `Sum` | Simplest. Right when nothing nests. |
| Type checks in a service | What this replaces. Breaks on every new depth, type or operation. |
| **Safe composite** (this project) | `Add` only on the composite. Mistakes are compile errors. |
| Transparent composite | `Add` and `Remove` on the interface. Leaves must throw. |
| Decorator | Holds **one** inner object and **adds** behavior. A composite holds **many** and **aggregates**. |
| Proxy | Holds **one** real object and **guards** access to it. |
| Visitor | Puts new operations **outside** the item classes. Pairs well with Composite. |
| Recursive SQL query | Better when the tree lives in a database and is large. |

> **Composite nests. Decorator adds. Proxy guards.**

## 9. Key Takeaways

- Use a composite when data is a **part-whole tree** and clients should treat one and many alike.
- Give leaf and composite **one interface**, and put the recursion **inside** the composite.
- Never check the type of a child. If you need to, the interface is missing something.
- Guard against **cycles** where children are added, and expose children **read-only**.
- Decide the **rounding policy** per level, write it down, and test it.
- Keep leaves **immutable**. A new item type should be one new class.
- Know the limits: recursion depth, and every new operation touches every class.

## References

- *Design Patterns: Elements of Reusable Object-Oriented Software*, Gamma, Helm, Johnson, Vlissides
- [Refactoring.Guru: Composite](https://refactoring.guru/design-patterns/composite)
- [Microsoft Learn: `MidpointRounding`](https://learn.microsoft.com/dotnet/api/system.midpointrounding)
- [Microsoft Learn: `ReadOnlyCollection<T>`](https://learn.microsoft.com/dotnet/api/system.collections.objectmodel.readonlycollection-1)
