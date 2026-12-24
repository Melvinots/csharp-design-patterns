# Template Method Pattern

> A C# / .NET example of importing product files from suppliers: a base class fixes the steps of every import, and a small subclass per file format fills in only the steps that differ.

## 1. Intent

Define the **skeleton** of an algorithm in a base class, and let subclasses fill in some of the steps **without changing the order** of the steps.

It works like a form with blanks. The text is printed and the same for everyone; each person fills in only the blanks.

> **Note:** Here the base class is `ProductImporter`, and the template method is `Import`. `CsvProductImporter` and `JsonProductImporter` fill in the blanks. The name has nothing to do with C++ or C# generics ("templates").

## 2. Problem

A shop imports product files from its suppliers. The CSV import was written first and then copied for JSON:

```csharp
public class CsvImporter
{
    public void Import(string content)
    {
        // read the CSV lines
        // check SKU, name and price
        // check for duplicates
        // save
    }
}

public class JsonImporter
{
    public void Import(string content)
    {
        // read the JSON
        // check SKU and name             <- the price check was added later, only to the CSV version
        // save                           <- duplicates are not checked
    }
}
```

- **The steps are copied**, and copies drift apart. A negative price from the JSON supplier ends up in the shop.
- **Every new rule must be added to every importer.**
- **Each new supplier copies everything**, although only the reading is different.

| Change request | Without a template method |
|---|---|
| Reject negative prices | Edit every importer, and forget one |
| A new supplier with XML files | Copy a complete importer |
| Save nothing if a file is broken | Rewrite the order of the steps everywhere |

## 3. Real-World Scenario

An online store receives product files. Every import has the same steps:

| Step | CSV supplier | JSON supplier | Kind of step |
|---|---|---|---|
| 1. Read the file | Lines with commas | JSON, prices in cents | **Required** blank |
| 2. Clean each row | Nothing to do | SKUs to upper case | **Optional** blank |
| 3. Check each row | Same rules | Same rules | Fixed |
| 4. Save the good rows | Same | Same | Fixed |

A bad row is rejected with a reason, and the others are still imported. If the file itself cannot be read, nothing is saved.

## 4. Implementation

**The base class with the template method:**

```csharp
public abstract class ProductImporter
{
    public ImportResult Import(string content)                       // the template method: not virtual
    {
        // ...

        foreach (var parsedRow in Parse(content))                    // step 1: required blank
        {
            number++;
            var row = Clean(parsedRow);                              // step 2: optional blank

            if (FindProblem(row, accepted) is { } problem)           // step 3: fixed
                rejected.Add(new RejectedRow(number, problem));
            else
                accepted.Add(row.Sku, new Product(row.Sku, row.Name, row.Price!.Value));
        }

        foreach (var product in accepted.Values)                     // step 4: fixed
        {
            _catalog.Save(product);
        }

        return new ImportResult(accepted.Count, rejected);
    }

    protected abstract IEnumerable<ProductRow> Parse(string content);

    protected virtual ProductRow Clean(ProductRow row) => row;

    private static string? FindProblem(ProductRow row, Dictionary<string, Product> accepted) { /* the rules */ }
}
```

The keyword on each step says what a subclass may do with it:

| Keyword | Step | A subclass... |
|---|---|---|
| `abstract` | `Parse` | **must** write it |
| `virtual` | `Clean` | **may** replace it (this is called a *hook*) |
| `private` | `FindProblem` | **cannot** touch it |
| none (not virtual) | `Import` | **cannot** override it |

**A subclass.** Only what is special about this supplier:

```csharp
public sealed class JsonProductImporter(ProductCatalog catalog) : ProductImporter(catalog)
{
    protected override IEnumerable<ProductRow> Parse(string content)
    {
        // ...deserialize, and turn cents into a price
    }

    protected override ProductRow Clean(ProductRow row) => row with { Sku = row.Sku.ToUpperInvariant() };
}
```

`CsvProductImporter` overrides only `Parse` and keeps the default `Clean`.

**Using it.** The caller works with the base class and does not care about the format:

```csharp
ProductImporter importer = new CsvProductImporter(catalog);

ImportResult result = importer.Import(content);
```

### Project Structure

```text
TemplateMethod/
├── TemplateMethod/                    # console app
│   ├── Importing/       ProductImporter, CsvProductImporter, JsonProductImporter,
│   │                    ProductRow, ImportResult
│   ├── Products/        Product, ProductCatalog
│   └── Program.cs
├── TemplateMethod.Tests/              # xUnit tests, hand-written fakes (no mocking library)
│   ├── Importing/       ProductImporterTests, CsvProductImporterTests, JsonProductImporterTests
│   └── Fakes/           FakeImporter, CultureScope
└── README.md
```

`TemplateMethod` references the repository's `Shared` project (for `DemoConsole`), so it builds inside the repository, not on its own.

### Running

```bash
dotnet run --project Behavioral/TemplateMethod/TemplateMethod
dotnet test Behavioral/TemplateMethod/TemplateMethod.Tests
```

The demo waits for **Enter** at the end. It imports one CSV and one JSON file, both with some bad rows, and shows the catalog. Expected output:

<details>
<summary>Expected output (click to expand)</summary>

```text
╔═════════════════════════════════════════════════════╗
║  Template Method Pattern: Importing Supplier Files  ║
╚═════════════════════════════════════════════════════╝

▶ CSV supplier
────────────────────────────────────────
  ✔  2 saved
  ✘  Product 2: The price is missing or unreadable.
  ✘  Product 4: The SKU TS-1 is in the file more than once.

▶ JSON supplier
────────────────────────────────────────
  ✔  1 saved
  ✘  Product 2: The name is missing.

▶ The catalog after both imports
────────────────────────────────────────
  SKU    Name     Price
  ------------------------
  MUG-1  Mug      250.00
  SO-1   Socks    99.50
  TS-1   T-Shirt  499.00


Press Enter to exit...
```

</details>

## 5. How It Works

```mermaid
classDiagram
    class ProductImporter {
        <<abstract>>
        +Import(content) ImportResult
        #Parse(content)* ProductRow[]
        #Clean(row) ProductRow
        -FindProblem(row, accepted) string
    }
    class CsvProductImporter {
        #Parse(content) ProductRow[]
    }
    class JsonProductImporter {
        #Parse(content) ProductRow[]
        #Clean(row) ProductRow
    }
    class ProductCatalog {
        +Products Product[]
        +Save(product)
    }
    class ImportResult {
        +SavedCount int
        +Rejected RejectedRow[]
    }

    ProductImporter <|-- CsvProductImporter
    ProductImporter <|-- JsonProductImporter
    ProductImporter --> ProductCatalog : saves to
    ProductImporter ..> ImportResult : returns
```

| Participant | Responsibility |
|---|---|
| `ProductImporter` (abstract class) | Owns the steps, their order and the shared rules. |
| `CsvProductImporter`, `JsonProductImporter` (concrete classes) | Fill in the steps that differ. They never call each other or the catalog. |
| `ProductRow` | A row as the supplier sent it, not checked yet. |
| `ProductCatalog` | Stores the products. |
| `Program` (client) | Calls `Import`. |

**Flow** (the JSON supplier)

```mermaid
sequenceDiagram
    participant Program
    participant Base as ProductImporter (base part)
    participant Json as JsonProductImporter (its part)
    participant Catalog as ProductCatalog

    Program->>Base: Import(content)
    Base->>Json: Parse(content)
    Json-->>Base: rows
    loop every row
        Base->>Json: Clean(row)
        Json-->>Base: SKU in upper case
        Note over Base: check the row
    end
    Base->>Catalog: Save(each good product)
    Base-->>Program: 1 saved, 1 rejected
```

`ProductImporter` and `JsonProductImporter` are **one object** here; the diagram shows which class the code is written in.

Notice the direction: the **base class calls the subclass**. Usually a subclass calls its base class. This idea has a name, the *Hollywood Principle*: "Don't call us, we'll call you."

**Design choices worth noting**

- **`Import` is not `virtual`.** In C#, methods cannot be overridden unless you allow it. So no importer can skip the checks or change the order.
- **Cleaning comes before checking.** `mug-1` and `MUG-1` are found as duplicates only because the SKU is corrected first. The base class guarantees this order.
- **Saving comes last.** If a file turns out to be broken half way, nothing has been saved yet.
- **Bad rows and bad files are different.** A bad row is normal and gets a reason in the result. A file that cannot be read throws a `FormatException`, whatever the format, so callers handle one kind of error.
- **Few blanks.** There are only two. Each extra blank makes the base class harder to understand.
- **The subclasses are `sealed`**, so the class tree stays one level deep.
- **Prices are read with the invariant culture.** `499.50` must not become `49950` on a German server.

**Testing** uses xUnit with hand-written fakes. 29 test cases (each `[InlineData]` or `[MemberData]` row counts). The tests were also checked by putting 25 defects into the code, one at a time: each one turned a test red.

| Area | Scenarios covered |
|---|---|
| Shared steps, without a file format | Good and bad rows together, every rule, duplicates, cleaning before checking, a broken file saves nothing, importing twice updates, empty content |
| CSV | Spaces, empty lines, Windows and Linux line endings, decimal point in every culture, too few or too many values, missing header |
| JSON | Cents, SKU in upper case, missing values, a file that is not JSON |

The shared steps are tested once, with a fake importer that returns fixed rows. A new importer only needs tests for its own steps.

## 6. When to Use It

- Several classes do **the same steps in the same order**, and only some steps differ.
- The order or some steps **must not be changed** by the variants.
- You find **copied code** with small differences.

Typical examples: importing and exporting files, reports, test set-up, frameworks that call your code.

Skip it when:

- The variants have **different steps** or another order. Forcing them into one skeleton leads to empty methods and flags.
- Only **one step** varies. Pass it in as a **Strategy** or a function.
- The behavior must **change at runtime**. A class cannot change its base class.
- The class **already needs another base class**. C# allows only one.

**Common pitfalls**

1. **A `virtual` template method**, so a subclass can bypass everything.
2. **Too many blanks.** A subclass with ten overrides is hard to write and to read.
3. **"Remember to call `base.Clean()`".** If something must always happen, put it in the template method.
4. **`if (this is CsvProductImporter)`** in the base class.
5. **Deep class trees**, where nobody knows which override runs.

## 7. Pros and Cons

**Pros**

- **Shared steps are written and tested once.** A new rule applies to every supplier.
- **The order is guaranteed.**
- **A new format is a small class.**
- **The compiler asks for required steps** (`abstract`).

**Cons**

- **Inheritance ties classes together.** A change in the base class affects all subclasses.
- To follow the code, you jump between base class and subclass.
- The choice is fixed when the object is created.

**Known limits**

- **The CSV reader is simple.** It does not support quotes, so names cannot contain a comma. Such a line is rejected, not misread. Use a library such as CsvHelper for real files.
- **The whole file is held in memory.**
- **The catalog is in memory**, and saving cannot fail. With a database, step 4 should be one transaction.

## 8. Alternatives

| Approach | Difference |
|---|---|
| Strategy | Swaps the **whole algorithm** through composition. See below. |
| Passing functions (`Func<...>`) | `Import(content, parse, clean)`. No inheritance, good for one or two steps. |
| Factory Method | Often **one step** of a template method: the step that creates an object. |
| Decorator | Adds steps **around** an object. Template Method fills in steps **inside** a fixed order. |
| Builder | Also has steps, but the **caller** decides which ones and when. |

**Template Method or Strategy?** Compare this project with the Strategy example in this repository:

| | Template Method (`ProductImporter`) | Strategy (`ShoppingCart`) |
|---|---|---|
| Varies | **Some steps** of an algorithm | The **whole** algorithm |
| How | **Inheritance**: the importer *is* a CSV importer | **Composition**: the cart *has* a discount |
| Switch at runtime | No | Yes |
| Who is in control | The base class | The context, which calls the strategy |

When both would work, many developers prefer Strategy, because composition is more flexible. Choose Template Method when the **fixed order** is the important part.

**You have already used this pattern.** In this repository's Bridge example, `SimulatedChannel` fixes the steps of sending, and each channel fills in `CreateDelivery`. In .NET, `BackgroundService` calls your `ExecuteAsync`.

## 9. Key Takeaways

- The base class owns the **order**; subclasses fill in the **blanks**.
- `abstract` = must, `virtual` = may, `private` or not virtual = cannot.
- Keep the template method itself **not virtual**.
- Keep the number of blanks **small**.
- The base class **calls the subclass**, not the other way round.
- Template Method uses **inheritance**. Strategy uses **composition**.

## References

- *Design Patterns: Elements of Reusable Object-Oriented Software*, Gamma, Helm, Johnson, Vlissides
- [Refactoring.Guru: Template Method](https://refactoring.guru/design-patterns/template-method)
- [Microsoft Learn: `abstract`](https://learn.microsoft.com/dotnet/csharp/language-reference/keywords/abstract)
- [Microsoft Learn: `BackgroundService`](https://learn.microsoft.com/dotnet/api/microsoft.extensions.hosting.backgroundservice)
