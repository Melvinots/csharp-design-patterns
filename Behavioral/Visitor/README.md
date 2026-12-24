# Visitor Pattern

> A C# / .NET example of a shopping cart with physical products, downloads and gift cards: tax, shipping weight and the customs form are each a separate class, and the items themselves know nothing about them.

## 1. Intent

Add **new operations** to a group of different classes **without changing those classes**.

It works like experts visiting a company. The tax advisor, the fire inspector and the cleaner all visit the same rooms, and each one does something different in the kitchen than in the office. The rooms only have to open the door.

> **Note:** Here the visitor interface is `ICartItemVisitor<TResult>`, and the door is the method `Accept`. The concrete visitors are `TaxCalculator`, `ShippingWeight` and `CustomsForm`. The tax rates are **examples**, not real tax rules.

## 2. Problem

A cart contains different kinds of items. Every question about them has another answer for each kind. The first idea is to put the answers into the items:

```csharp
public class PhysicalProduct
{
    public decimal CalculateTax() { /* ... */ }
    public decimal GetShippingWeight() { /* ... */ }
    public string WriteCustomsLine() { /* ... */ }
    // next month: loyalty points, export for accounting, ...
}
```

The second idea is a type check outside the items:

```csharp
decimal CalculateTax(ICartItem item)
{
    if (item is PhysicalProduct) return item.Price * 0.12m;
    if (item is DigitalProduct) return item.Price * 0.05m;
    return 0m;                              // a gift card... or something we forgot?
}
```

- **In the items:** each class collects knowledge about tax, parcels and customs. One tax rule is spread over all item classes.
- **With type checks:** a new kind of item is silently treated like the last case. Nobody notices the missing tax.

| Change request | Methods in the items | Type checks |
|---|---|---|
| Add loyalty points | Edit every item class | Write another `if` chain |
| Change the tax rules | Edit every item class | Edit one method |
| Add a new kind of item | Write one class | Find every `if` chain yourself |

## 3. Real-World Scenario

An online store asks three questions about each item in a cart:

| | Physical product | Digital product | Gift card |
|---|---|---|---|
| **Tax** | 12 % | 5 % | None: paid when the card is used |
| **Shipping weight** | Its weight | 0 | 0 |
| **Customs form** | One line | Nothing | Nothing |

Each **row** is one visitor. Each **column** is one item class.

## 4. Implementation

**The visitor interface.** One method for each kind of item:

```csharp
public interface ICartItemVisitor<out TResult>
{
    TResult Visit(PhysicalProduct product);
    TResult Visit(DigitalProduct product);
    TResult Visit(GiftCard giftCard);
}
```

**The items.** They only open the door:

```csharp
public interface ICartItem
{
    string Name { get; }
    decimal Price { get; }

    TResult Accept<TResult>(ICartItemVisitor<TResult> visitor);
}

public sealed class DigitalProduct : ICartItem
{
    // ...

    public TResult Accept<TResult>(ICartItemVisitor<TResult> visitor) => visitor.Visit(this);
}
```

**A concrete visitor.** One complete row of the table:

```csharp
public sealed class ShippingWeight : ICartItemVisitor<decimal>
{
    public decimal Visit(PhysicalProduct product) => product.WeightKg;

    public decimal Visit(DigitalProduct product) => 0m;

    public decimal Visit(GiftCard giftCard) => 0m;
}
```

**Using it:**

```csharp
var weight = new ShippingWeight();
decimal parcelWeight = cart.Sum(item => item.Accept(weight));
```

### Project Structure

```text
Visitor/
├── Visitor/                           # console app
│   ├── Items/           ICartItem, ICartItemVisitor, PhysicalProduct, DigitalProduct, GiftCard
│   ├── Visitors/        TaxCalculator, ShippingWeight, CustomsForm
│   └── Program.cs
├── Visitor.Tests/                     # xUnit tests, hand-written fakes (no mocking library)
│   ├── Items/           CartItemTests
│   ├── Visitors/        VisitorTests
│   └── Fakes/           FakeVisitor, CultureScope
└── README.md
```

`Items/` never refers to `Visitors/`. `Visitor` references the repository's `Shared` project (for `DemoConsole`), so it builds inside the repository, not on its own.

### Running

```bash
dotnet run --project Behavioral/Visitor/Visitor
dotnet test Behavioral/Visitor/Visitor.Tests
```

The demo waits for **Enter** at the end. It asks three questions about the same cart. Expected output:

<details>
<summary>Expected output (click to expand)</summary>

```text
╔═══════════════════════════════════════════╗
║  Visitor Pattern: Questions About a Cart  ║
╚═══════════════════════════════════════════╝

▶ Two visitors look at every item
────────────────────────────────────────
  Item                  Price    Tax     Weight (kg)
  ----------------------------------------------------
  Coffee Grinder        1200.00  144.00  1.50
  Coffee Beans          450.00   54.00   0.50
  Barista Video Course  800.00   40.00   0.00
  Gift card             500.00   0.00    0.00

  Total tax       : 238.00
  Parcel weight   : 2.00 kg

▶ A third one writes the customs form
────────────────────────────────────────
  ✔  Coffee Grinder, 1.50 kg, value 1200.00
  ✔  Coffee Beans, 0.50 kg, value 450.00
  ℹ  Three operations, and no item class knows about tax, parcels or customs.

Press Enter to exit...
```

</details>

## 5. How It Works

```mermaid
classDiagram
    class ICartItem {
        <<interface>>
        +Name string
        +Price decimal
        +Accept(visitor) TResult
    }
    class ICartItemVisitor~TResult~ {
        <<interface>>
        +Visit(PhysicalProduct) TResult
        +Visit(DigitalProduct) TResult
        +Visit(GiftCard) TResult
    }
    class PhysicalProduct {
        +WeightKg decimal
    }
    class DigitalProduct
    class GiftCard
    class TaxCalculator
    class ShippingWeight
    class CustomsForm

    ICartItem <|.. PhysicalProduct
    ICartItem <|.. DigitalProduct
    ICartItem <|.. GiftCard
    ICartItemVisitor~TResult~ <|.. TaxCalculator : decimal
    ICartItemVisitor~TResult~ <|.. ShippingWeight : decimal
    ICartItemVisitor~TResult~ <|.. CustomsForm : string or null
    ICartItem ..> ICartItemVisitor~TResult~ : accepts
```

| Participant | Responsibility |
|---|---|
| `ICartItemVisitor<TResult>` (visitor) | One `Visit` method per kind of item. |
| `TaxCalculator`, `ShippingWeight`, `CustomsForm` (concrete visitors) | One operation each, for all kinds of items. |
| `ICartItem` (element) | Promises an `Accept` method. |
| `PhysicalProduct`, `DigitalProduct`, `GiftCard` (concrete elements) | Hold their data and call the right `Visit`. |
| `Program` (client) | Has the cart, and sends visitors to it. |

**Flow** (tax for a digital product)

```mermaid
sequenceDiagram
    participant Program
    participant Item as DigitalProduct (seen as ICartItem)
    participant Tax as TaxCalculator

    Program->>Item: Accept(tax)
    Note over Item: "I am a DigitalProduct"
    Item->>Tax: Visit(this)
    Note over Tax: Visit(DigitalProduct): 5 %
    Tax-->>Item: 40.00
    Item-->>Program: 40.00
```

**Why is `Accept` necessary?** Why not simply call `tax.Visit(item)`?

`item` is declared as `ICartItem`, and there is no `Visit(ICartItem)`. C# selects between methods with the same name while **compiling**, using the declared type. Only the item itself knows its real type. Inside `DigitalProduct`, `this` *is* a `DigitalProduct`, so `visitor.Visit(this)` selects the right method.

Two decisions are made, one after the other: *which item?* (`Accept`) and *which operation?* (`Visit`). This is called **double dispatch**.

**Design choices worth noting**

- **Visitors return a result** (`TResult`). The original pattern uses `void`, and visitors collect results in fields. Returning is simpler, and a visitor without fields can be used again safely.
- **`Accept` is written in every item**, although the text is the same. In a shared base class, `this` would have the type of the base class, and it would not compile.
- **There is no default case.** A new kind of item adds a method to the interface, and every visitor that lacks it **fails to compile**.
- **The visitor interface is next to the items**, because the two belong together. The visitors themselves are separate.
- **The caller does the loop.** The visitor only looks at one item at a time.

**Testing** uses xUnit with hand-written fakes. 11 test cases (each data row counts). The tests were also checked by putting 23 defects into the code, one at a time: each one turned a test red.

| Area | Scenarios covered |
|---|---|
| Items | Each kind calls its own `Visit` with itself and returns the result, valid and invalid values |
| Tax | One rate per kind, rounding |
| Weight and customs | Only physical products count, same text in every culture |

## 6. When to Use It

- There is a **fixed group of classes**, and **new operations** are added often.
- The operations **do not belong** in the classes (tax, export, statistics).
- Each operation needs **different code for each kind**.

Typical examples: compilers and code analysis (`CSharpSyntaxWalker` in Roslyn), LINQ expression trees (`ExpressionVisitor` in .NET), exporting documents to several formats.

Skip it when:

- **New kinds** are added often. Each one changes every visitor.
- All kinds are treated **the same**. A simple method is enough.
- There are only one or two operations. A `switch` is easier (see section 8).

**Common pitfalls**

1. **Choosing it for a group that keeps growing.**
2. **Visitors that remember results** and are used twice by accident, so totals are counted double.
3. **Making private data public** only for a visitor.
4. **A default `Visit` that does nothing**, which hides forgotten cases again.

## 7. Pros and Cons

**Pros**

- **A new operation is one new class.** Nothing else changes.
- **Everything about one operation is in one place.**
- **The items stay small.**
- **The compiler finds forgotten cases.**

**Cons**

- **A new kind of item changes every visitor.**
- `Accept` and `Visit` are confusing at first.
- Visitors see only the public data of an item.

**You must choose which direction is easy:**

| | New operation | New kind of item |
|---|---|---|
| Methods in the items | Change all items | **One new class** |
| Visitor | **One new class** | Change all visitors |

**Known limits**

- **Tax rates are examples** and written in the code.
- **There are no quantities or discounts.**
- **Tax is rounded per item**, and some countries require rounding the total.

## 8. Alternatives

| Approach | Difference |
|---|---|
| Methods in the items | Best if kinds change more often than operations. |
| `switch` with type patterns | See below. |
| Strategy | **One** way to do **one** thing, exchangeable. A visitor has a method for **each kind** of object. |
| Iterator | Decides **how to walk** through the items. A visitor decides **what to do** with each. |
| Composite | Often used together: a visitor can go through a whole tree. |
| Decorator | Adds behavior to **one object**. A visitor adds an operation to a **group of classes**. |

**In modern C#, a `switch` is often enough:**

```csharp
static decimal ShippingWeight(ICartItem item) => item switch
{
    PhysicalProduct product => product.WeightKg,
    DigitalProduct or GiftCard => 0m,
    _ => throw new NotSupportedException($"Unknown item: {item.GetType().Name}")
};
```

It is shorter and needs no `Accept`. The difference: if you add a new kind of item, the `switch` fails while the program is **running**, and the visitor while **compiling**. For a few operations, use the `switch`. For many operations, or a library that others extend, the visitor is safer.

## 9. Key Takeaways

- One visitor = **one operation** for all kinds of objects.
- `Accept` is only a door: `visitor.Visit(this)`.
- **New operations are easy, new kinds are expensive.**
- The compiler reports every forgotten case.
- In C#, first ask whether a `switch` is enough.

## References

- *Design Patterns: Elements of Reusable Object-Oriented Software*, Gamma, Helm, Johnson, Vlissides
- [Refactoring.Guru: Visitor](https://refactoring.guru/design-patterns/visitor)
- [Microsoft Learn: `ExpressionVisitor`](https://learn.microsoft.com/dotnet/api/system.linq.expressions.expressionvisitor)
- [Microsoft Learn: Pattern matching](https://learn.microsoft.com/dotnet/csharp/fundamentals/functional/pattern-matching)
