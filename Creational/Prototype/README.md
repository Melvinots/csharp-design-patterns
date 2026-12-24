# Prototype Pattern

> A C# / .NET example of a shop's "Duplicate listing" button: each product listing knows how to copy itself, so the copy is complete, independent, and starts as a clean draft.

## 1. Intent

Create new objects by **copying an existing one** (the prototype), instead of building them from zero, and without the caller knowing the concrete class.

> **Note:** Here the prototype is `Listing`, with `PhysicalListing` and `DigitalListing` as concrete prototypes. `ListingTemplates` is a *prototype registry*: it keeps ready-made listings by name and hands out copies. The project does not use .NET's `ICloneable`. See [Alternatives](#8-alternatives).

## 2. Problem

A seller has a blue T-shirt in the shop and wants the same page for a red one. The first version copies it from the outside:

```csharp
Listing copy;

if (original is PhysicalListing p)
    copy = new PhysicalListing { Sku = newSku, Title = p.Title, Price = p.Price, Tags = p.Tags };   // weight forgotten
else if (original is DigitalListing d)
    copy = new DigitalListing { Sku = newSku, Title = d.Title, Price = d.Price, Tags = d.Tags };    // file formats forgotten
```

- **The tags are shared, not copied.** `Tags = p.Tags` copies the *reference*, so both listings use the same list. Add "red" to the copy, and the blue shirt has it too.
- **Fields are forgotten**, and nothing warns about it.
- **The caller must know every class.** A new kind of listing means another `else if`.
- **It only works if everything is public.** Private data cannot be copied from the outside.

| Change request | Without a prototype |
|---|---|
| Add a field to a listing | Find every place that copies listings |
| Add a new kind of listing | Another `else if` in each of those places |
| Copies must start as drafts | A rule repeated by every caller |

## 3. Real-World Scenario

An online store sells physical products and downloads. Sellers rarely start from an empty page. They **duplicate** a listing and change a few details, or start from a **template** such as "shirt" or "e-book".

A duplicate is not an exact copy, and that is the interesting part:

| Data | In the copy | Why |
|---|---|---|
| Title, price, weight | Copied | Plain values |
| Tags, photos, file formats | A **new list** with the same items | Editing one listing must not change the other |
| Each `Photo` | **Shared** | It is immutable, so sharing is safe |
| SKU | **New**, given by the caller | It must be unique |
| Published | **Reset** to draft | The seller has not checked the page yet |
| Stock | **Reset** to 0 | Copying a page does not create products |

## 4. Implementation

**The prototype.** The base class copies what every listing has, in a *copy constructor*:

```csharp
public abstract class Listing
{
    private readonly List<string> _tags = [];
    private readonly List<Photo> _photos = [];

    protected Listing(Listing source, string newSku)
        : this(newSku, source.Title, source.Price)
    {
        _tags.AddRange(source._tags);          // a new list with the same items
        _photos.AddRange(source._photos);
    }                                          // IsPublished is left out: a copy is a draft

    public abstract Listing Clone(string newSku);
}
```

**A concrete prototype.** Each class adds only its own data:

```csharp
public sealed class PhysicalListing : Listing
{
    private PhysicalListing(PhysicalListing source, string newSku)
        : base(source, newSku)
    {
        WeightKg = source.WeightKg;            // Stock is left out: it starts at 0
    }

    public override PhysicalListing Clone(string newSku) => new(this, newSku);
}
```

**Duplicating a listing:**

```csharp
var redShirt = blueShirt.Clone("TS-RED");
redShirt.Rename("Red T-Shirt");
redShirt.AddTag("new");                        // the blue shirt does not get this tag
```

**The registry.** It works with any listing, because it only calls `Clone`:

```csharp
public sealed class ListingTemplates
{
    private readonly Dictionary<string, Listing> _templates = [];

    public void Register(string name, Listing listing) { /* stores a copy */ }

    public Listing Create(string name, string newSku)
    {
        // ...find the template

        return template.Clone(newSku);
    }
}
```

### Project Structure

```text
Prototype/
├── Prototype/                         # console app
│   ├── Listings/        Listing, PhysicalListing, DigitalListing
│   ├── Models/          Photo
│   ├── Templates/       ListingTemplates
│   └── Program.cs
├── Prototype.Tests/                   # xUnit tests, no mocking library
│   ├── Listings/        ListingCloneTests, ListingRulesTests
│   ├── Templates/       ListingTemplatesTests
│   └── TestData.cs
└── README.md
```

`Prototype` references the repository's `Shared` project (for `DemoConsole`), so it builds inside the repository, not on its own.

### Running

```bash
dotnet run --project Creational/Prototype/Prototype
dotnet test Creational/Prototype/Prototype.Tests
```

The demo waits for **Enter** at the end. It duplicates a T-shirt and edits the copy, then creates two listings from templates. Expected output:

<details>
<summary>Expected output (click to expand)</summary>

```text
╔══════════════════════════════════════════════════╗
║  Prototype Pattern: Duplicate a Product Listing  ║
╚══════════════════════════════════════════════════╝

▶ Duplicate a listing, then edit the copy
────────────────────────────────────────
  SKU      Class            Title         Price   Tags         Status
  ------------------------------------------------------------------------
  TS-BLUE  PhysicalListing  Blue T-Shirt  499.00  cotton       Published
  TS-RED   PhysicalListing  Red T-Shirt   499.00  cotton, new  Draft

  Blue stock      : 25
  Red stock       : 0
  Same tag list?  : False
  Same photo?     : True
  ℹ  The list must be separate. The photo cannot change, so sharing it is safe.

▶ Create listings from templates
────────────────────────────────────────
  SKU       Class            Title            Price   Tags    Status
  --------------------------------------------------------------------
  TS-GREEN  PhysicalListing  Blue T-Shirt     499.00  cotton  Draft
  EB-001    DigitalListing   Untitled e-book  199.00  e-book  Draft


Press Enter to exit...
```

</details>

## 5. How It Works

```mermaid
classDiagram
    class Listing {
        <<abstract>>
        +Sku string
        +Title string
        +Price decimal
        +IsPublished bool
        +Tags string[]
        +Photos Photo[]
        #Listing(source, newSku)
        +Clone(newSku)* Listing
    }
    class PhysicalListing {
        +WeightKg decimal
        +Stock int
        +Clone(newSku) PhysicalListing
    }
    class DigitalListing {
        +FileFormats string[]
        +Clone(newSku) DigitalListing
    }
    class ListingTemplates {
        +Register(name, listing)
        +Create(name, newSku) Listing
    }
    class Photo {
        <<immutable>>
        +Url string
        +AltText string
    }

    Listing <|-- PhysicalListing
    Listing <|-- DigitalListing
    Listing o-- "many" Photo : may share
    ListingTemplates o-- "many" Listing : clones
```

| Participant | Responsibility |
|---|---|
| `Listing` (prototype) | Declares `Clone` and copies the data every listing has. |
| `PhysicalListing`, `DigitalListing` (concrete prototypes) | Copy their own data and decide what a copy must not get. |
| `ListingTemplates` (prototype registry) | Keeps templates by name and returns copies. Never checks the class. |
| `Photo` | Immutable data that copies can share. |
| `Program` (client) | Duplicates listings and edits the copies. |

**Flow**

```mermaid
sequenceDiagram
    participant Client
    participant Blue as blueShirt
    participant Red as redShirt

    Client->>Blue: Clone("TS-RED")
    Blue->>Red: private constructor (source, newSku)
    Note over Red: base class: title, price, new lists<br/>PhysicalListing: weight
    Red-->>Client: an independent draft
    Client->>Red: Rename("Red T-Shirt")
    Note over Blue: unchanged
```

1. The client calls `Clone` with a new SKU. It does not need to know the class.
2. The listing passes itself to its own private copy constructor.
3. The base class copies the shared data into **new lists**. The subclass then copies its own data.
4. Published status and stock are not copied, so they keep their starting values.
5. The client edits the copy. The original does not change.

**Shallow copy and deep copy**

This is the most important idea in the pattern:

| | Shallow copy | Deep copy |
|---|---|---|
| `int`, `decimal`, `bool` | Copied | Copied |
| Lists and other objects | Both point to the **same** object | Each has its **own** |
| Risk | A change shows up in both | More work, more memory |
| In C# | `MemberwiseClone()`, `with` on a record | You write it yourself |

This project uses the middle way, which is often the best: **copy what can change, share what cannot.** The tag list can change, so it is copied. A `Photo` or a `string` cannot, so it is shared.

**Design choices worth noting**

- **The object copies itself.** Only code inside the class can read `_tags`, so nothing has to be made public for copying.
- **`Clone` requires a new SKU.** Two listings with the same SKU would be a bug, so the method asks for it instead of trusting the caller to change it later.
- **What is not copied is a decision.** Stock and published status are left out on purpose, with a comment in the code. A mechanical copy such as `MemberwiseClone()` would take them along.
- **`Clone` returns the exact class.** `PhysicalListing.Clone` returns a `PhysicalListing`, so `blueShirt.Clone("TS-RED").Stock` needs no cast. C# calls this a *covariant return type*.
- **The concrete classes are `sealed`.** A subclass that forgets to override `Clone` would return an object of the wrong class. `sealed` makes that impossible.
- **The registry stores a copy.** Otherwise, editing the listing after registering it would silently change the template.
- **Validation runs for copies too.** The copy constructor calls the normal one, so a blank SKU is rejected in both cases.

**Testing** uses xUnit. 31 test cases (each `[InlineData]` or `[MemberData]` row counts). The tests were also checked by putting 28 defects into the code, one at a time: each one turned a test red.

| Area | Scenarios covered |
|---|---|
| What is copied | Same class and content for every kind of listing, plus weight and file formats |
| What is not copied | New SKU, draft status, no stock, and the original keeps its own |
| Independence | Changing the copy leaves the original alone and the other way round, a copy of a copy |
| Templates | The right class comes back, templates cannot be changed through a copy or through the registered listing, duplicate and unknown names |
| Input rules | Blank text, null photo or listing, negative price, weight and stock quantity |

The shared copy rules run against every listing in `TestData`. A new kind of listing joins them with one line there.

## 6. When to Use It

- Users **duplicate and edit** things: listings, documents, invoices, slides.
- Objects start from **ready-made templates** with small changes.
- You must copy an object but only know its **base class or interface**.
- Creating an object is **expensive**, and copying a finished one is cheaper.

Skip it when:

- The object is **immutable**. Nobody can change it, so share it, or use `with` for a changed version.
- The object is **simple**. Calling its constructor is clearer.
- It holds something that **cannot be copied**, such as a database connection or an open file.

**Common pitfalls**

1. **A shallow copy by accident.** The bug appears later, in a different object.
2. **A new field that is not added to the copy constructor.** The compiler does not warn, so keep the test data fully filled and check new fields in the clone tests.
3. **Copying the identity**: the same id, SKU or invoice number twice.
4. **Copying state that should start again**: published, paid, stock, creation date.
5. **Expecting `with` to make a deep copy.** It does not: lists inside a record are shared.
6. **Objects that point to each other.** A simple deep copy can then run forever.

## 7. Pros and Cons

**Pros**

- **Complete and independent copies**, with the copy rules in one place.
- **The caller does not need the concrete class.** No `if` or `switch` on the type.
- **Private data stays private.**
- **Templates are ordinary objects**, created and changed at runtime.

**Cons**

- Every class needs its own copy code, which has to be kept up to date.
- Deciding between copying and sharing takes thought for every field.
- Deep object structures are hard to copy correctly.

**Known limits**

- **SKU uniqueness is not checked.** `Clone` asks for a new SKU but cannot know which ones exist. A real shop would check the database.
- **Templates live in memory** and are gone when the app stops.
- **A template keeps the title it was registered with**, as the "Blue T-Shirt" named `TS-GREEN` in the demo shows. The seller is expected to rename it.
- **The classes are not thread-safe.**

## 8. Alternatives

| Approach | Difference |
|---|---|
| `ICloneable` | Built into .NET, but it returns `object` and does not say whether the copy is shallow or deep. Microsoft advises against it in public APIs. |
| `MemberwiseClone()` | One line, copies every field, but **shallow**. Lists are shared, and stock and status come along. |
| Record with `with` | Excellent for **immutable** data. Also shallow, so mutable lists are shared. |
| Copy through JSON | A quick deep copy, but slow, and it can lose private data and the concrete class. |
| Factory Method / Abstract Factory | Create from a **class**. Prototype creates from an **existing object**, with its current values. |
| Builder | Assembles a new object **step by step**. Prototype starts from a finished one. |
| Flyweight | The opposite idea: it **shares** one object instead of copying it. Safe only when it is immutable. |

> **Flyweight shares what never changes. Prototype copies what will.**

## 9. Key Takeaways

- Let an object **copy itself**: it knows its private data and its own class.
- **Copy what can change, share what cannot.**
- Decide what a copy should **not** get: identity, status, stock.
- `MemberwiseClone()` and `with` are **shallow**.
- Test independence in **both directions**.
- If the object is immutable, you probably do not need this pattern.

## References

- *Design Patterns: Elements of Reusable Object-Oriented Software*, Gamma, Helm, Johnson, Vlissides
- [Refactoring.Guru: Prototype](https://refactoring.guru/design-patterns/prototype)
- [Microsoft Learn: `Object.MemberwiseClone`](https://learn.microsoft.com/dotnet/api/system.object.memberwiseclone)
- [Microsoft Learn: `ICloneable`](https://learn.microsoft.com/dotnet/api/system.icloneable)
