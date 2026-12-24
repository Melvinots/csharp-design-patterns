# Singleton Pattern

> A C# / .NET example of one shared, thread-safe, in-memory product catalog: the price tag and the shopping cart use the same object, the products are loaded once, and one refresh updates everyone. The "only one" guarantee comes from the DI container.

## 1. Intent

Ensure a class has **only one instance** for the lifetime of the application, and give every consumer access to that same instance.

It works like the clock in a train station. Everyone looks at the same one. If each passenger brought their own, they would disagree about the time.

> **Note:** This project uses a **DI-managed singleton** (`AddSingleton`), the form most common in modern .NET. DI means *dependency injection*: a class receives the objects it needs instead of creating them. The classic GoF version makes the class enforce its own uniqueness with a private constructor and a `static Instance`. See [Alternatives](#8-alternatives). The product database is **simulated** by a list in memory.

## 2. Problem

A web store reads product names and prices on almost every request, but they rarely change. The first attempt is a catalog class that loads everything into memory:

```csharp
public class PriceTag
{
    public string TextFor(int productId)
    {
        var catalog = new ProductCatalog();   // loads ALL products from the database, every call
        return catalog.GetById(productId).Name;
    }
}
```

When many classes create their own copy:

- **Waste:** every `new` repeats the expensive load.
- **Inconsistency:** each copy is loaded at a different moment, so the price tag and the cart can show different prices for the same product.
- **No single place to refresh:** updating the data means finding every copy.
- **Hard to test:** the class creates its own data source, so a test can't replace it.

The obvious shortcut, a `static` class or a hand-written `static Instance`, shares one copy but hides the dependency, can't be swapped for a fake, and invites global mutable state.

| Change request | Without a shared catalog |
|---|---|
| Show a new price everywhere | Find and reload every copy |
| Load the products less often | Change every class that creates a catalog |
| Test the price tag without a database | Impossible |

## 3. Real-World Scenario

An online store shows prices on product pages and in the cart. The catalog must:

- be **loaded once**, then read by many requests at the same time,
- show **the same price everywhere** after a refresh,
- **keep serving the last good data** if a refresh fails,
- be **replaceable in tests**.

## 4. Implementation

**The registration.** This is where "only one" is decided:

```csharp
public static IServiceCollection AddProductCatalog(this IServiceCollection services, IProductLoader loader)
{
    ArgumentNullException.ThrowIfNull(loader);

    services.AddSingleton(loader);
    services.AddSingleton<IProductCatalog, InMemoryProductCatalog>();   // one object for the whole app

    return services;
}
```

**The singleton.** `InMemoryProductCatalog` is a normal class with a public constructor. Its data is an **immutable snapshot** that is replaced as a whole, never edited (shortened):

```csharp
public sealed class InMemoryProductCatalog : IProductCatalog
{
    private readonly IProductLoader _loader;
    private readonly SemaphoreSlim _refreshLock = new(1, 1);
    private FrozenDictionary<int, Product> _products = FrozenDictionary<int, Product>.Empty;

    public Product? GetById(int id)
    {
        var snapshot = Volatile.Read(ref _products);            // read the field once
        return snapshot.TryGetValue(id, out var product) ? product : null;
    }

    public async Task RefreshAsync(CancellationToken ct)
    {
        await _refreshLock.WaitAsync(ct);                       // one refresh at a time
        try
        {
            var products = await _loader.LoadAllAsync(ct);      // load first, publish later

            // ...throws if the loader returned an id twice

            Volatile.Write(ref _products, products.ToFrozenDictionary(p => p.Id));   // swap in one step
        }
        finally { _refreshLock.Release(); }
    }
}
```

**The consumers.** They ask for the interface and never know that the catalog is shared:

```csharp
public sealed class PriceTag(IProductCatalog catalog)
{
    public string TextFor(int productId)
        => catalog.GetById(productId) is { } product
            ? string.Create(CultureInfo.InvariantCulture, $"{product.Name}: {product.Price:F2}")
            : "Not available";
}
```

**Putting it together:**

```csharp
using var provider = new ServiceCollection()
    .AddProductCatalog(new SimulatedProductLoader())
    .AddTransient<PriceTag>()
    .AddTransient<CartLine>()
    .BuildServiceProvider();

var priceTag = provider.GetRequiredService<PriceTag>();     // both receive
var cartLine = provider.GetRequiredService<CartLine>();     // the same catalog
```

### Project Structure

```text
Singleton/
├── Singleton/                         # console app
│   ├── Catalog/         IProductCatalog, InMemoryProductCatalog, CatalogRegistration,
│   │                    IProductLoader, SimulatedProductLoader, Product
│   ├── Shop/            PriceTag, CartLine
│   └── Program.cs
├── Singleton.Tests/                   # xUnit tests, hand-written fakes (no mocking library)
│   ├── Fakes/           FakeProductLoader, CultureScope
│   ├── CatalogRegistrationTests.cs
│   ├── ConsumerTests.cs
│   ├── InMemoryProductCatalogTests.cs
│   └── SimulatedProductLoaderTests.cs
└── README.md
```

`Singleton` references the repository's `Shared` project (for `DemoConsole`), so it builds inside the repository, not on its own.

### Running

```bash
dotnet run --project Creational/Singleton/Singleton
dotnet test Creational/Singleton/Singleton.Tests
```

The demo waits for **Enter** at the end. It compares a shared catalog with separate ones, changes a price, lets a refresh fail, and asks for the catalog from many threads. Expected output:

<details>
<summary>Expected output (click to expand)</summary>

```text
╔═══════════════════════════════════════════════════════╗
║  Singleton Pattern: One Product Catalog for Everyone  ║
╚═══════════════════════════════════════════════════════╝

▶ One catalog for everyone (AddSingleton)
────────────────────────────────────────
  Same catalog?   : Yes
  Times loaded    : 1
  Price tag       : Keyboard: 1500.00
  Cart, 2 pieces  : 3000.00

▶ Without a singleton (AddTransient)
────────────────────────────────────────
  Same catalog?   : No
  Times loaded    : 2
  ℹ  Every consumer would have to load all products again, and could show an older price.

▶ The price changes to 1750
────────────────────────────────────────
  ⚙  Before the refresh
  Price tag       : Keyboard: 1500.00
  Cart, 2 pieces  : 3000.00

  ⚙  After one refresh
  Price tag       : Keyboard: 1750.00
  Cart, 2 pieces  : 3500.00

▶ A refresh fails
────────────────────────────────────────
  ✘  The product database is not available.
  ℹ  The catalog keeps the last good prices:
  Price tag       : Keyboard: 1750.00
  Cart, 2 pieces  : 3500.00

▶ 1000 parallel requests to a new container
────────────────────────────────────────
  Catalogs created: 1

Press Enter to exit...
```

</details>

## 5. How It Works

```mermaid
classDiagram
    class IProductCatalog {
        <<interface>>
        +GetById(id) Product
        +RefreshAsync(ct) Task
    }
    class InMemoryProductCatalog {
        -FrozenDictionary _products
        -SemaphoreSlim _refreshLock
        +GetById(id) Product
        +RefreshAsync(ct) Task
    }
    class IProductLoader {
        <<interface>>
        +LoadAllAsync(ct) Task
    }
    class SimulatedProductLoader {
        +LoadCount int
        +IsOffline bool
        +ChangePrice(productId, newPrice)
    }
    class PriceTag {
        +TextFor(productId) string
    }
    class CartLine {
        +TotalFor(productId, quantity) decimal
    }

    IProductCatalog <|.. InMemoryProductCatalog
    IProductLoader <|.. SimulatedProductLoader
    InMemoryProductCatalog --> IProductLoader : loads through
    PriceTag --> IProductCatalog : reads
    CartLine --> IProductCatalog : reads
```

| Participant | Responsibility |
|---|---|
| `InMemoryProductCatalog` (singleton) | Holds the current snapshot and swaps it safely. |
| `IProductCatalog` | What consumers depend on. |
| `CatalogRegistration` and the DI container | Create the catalog once, and give the same object to everyone. |
| `IProductLoader` / `SimulatedProductLoader` | Load all products. |
| `PriceTag`, `CartLine` (clients) | Use the catalog without knowing that it is shared. |

**Flow**

```mermaid
sequenceDiagram
    participant Program
    participant Container as DI container
    participant Catalog as InMemoryProductCatalog
    participant Loader as IProductLoader

    Program->>Container: get IProductCatalog
    Container->>Catalog: new (only the first time)
    Container-->>Program: the catalog
    Program->>Catalog: RefreshAsync()
    Catalog->>Loader: LoadAllAsync()
    Loader-->>Catalog: all products
    Note over Catalog: swap the snapshot
    Program->>Container: get PriceTag
    Container-->>Program: PriceTag with the same catalog
    Program->>Container: get CartLine
    Container-->>Program: CartLine with the same catalog
```

**Design choices worth noting**

- **DI keeps it single, not the class.** The class stays ordinary, so tests can create as many as they like. The demo uses this too: with `AddTransient`, the same class gives two separate catalogs.
- **Immutable snapshot, swapped whole.** A reader sees either the complete old data or the complete new data, never a half-updated table. Editing a shared `Dictionary` while others read it is not thread-safe.
- **Read the field once.** `GetById` copies the reference into a local variable. Reading `_products` twice in one method could mix two different snapshots.
- **One refresh at a time.** The semaphore means two refreshes never race to publish.
- **Load first, publish later.** A failed load leaves the old snapshot untouched.
- **The container is thread-safe.** Even if 1000 threads ask at the same time, it creates one object.

**Service lifetimes**

| Lifetime | One instance per | Typical use |
|---|---|---|
| `Transient` | every injection | Lightweight, stateless services. |
| `Scoped` | HTTP request (scope) | `DbContext`, per-request services. |
| `Singleton` | the whole application | Shared caches, configuration snapshots, expensive clients. |

**Testing** uses xUnit with hand-written fakes. 21 test cases. The tests were also checked by putting 19 defects into the code, one at a time: each one turned a test red.

| Area | Scenarios covered |
|---|---|
| Registration | The same catalog in every scope and for 1000 threads, consumers share it and see the same refresh |
| Catalog | Before and after a refresh, unknown ids, changed data, failed and cancelled refreshes, duplicate ids |
| Threads | Five refreshes run one at a time, and readers never see missing or half-updated data during refreshes |
| Consumers | Same text in every culture, unknown products, invalid quantity |
| Simulated loader | Price changes, offline, cancelled, invalid values |

## 6. When to Use It

- The object is **expensive to create** (a large load, a parse, a connection) and should be built once.
- Its state is **the same for every caller** and is read far more often than it changes: caches, configuration snapshots, reference data.
- Consistency needs **one source of truth**, so every part of the app sees the same values.
- It wraps a **shared resource** that should not be duplicated.

Skip it when:

- The object holds **per-user or per-request state** (a shopping cart, the current user, a builder). A shared instance would leak one caller's data into another's.
- You only want **convenient global access**. That is a global variable in disguise.
- A scoped or transient service does the job. "Expensive" should be measured, not guessed.

**Common pitfalls**

1. **Captive dependency.** A singleton that takes a scoped service (such as `DbContext`) keeps that one instance forever and shares it across threads. Use `IDbContextFactory<T>` or `IServiceScopeFactory`.
2. **Not thread-safe.** Many requests share the instance at once. Replace state with a new snapshot instead of mutating it.
3. **Reading a shared field more than once** in a method and assuming it did not change.
4. **Per-user data in a singleton.**
5. **Hand-writing `static Instance` in a DI-based app.** Let the container do it.
6. **Serving data before the first load finishes.** Here, `Program` refreshes the catalog before anyone reads it.

## 7. Pros and Cons

**Pros**

- **One load, one copy:** the expensive work is not repeated for each consumer.
- **Consistent:** every consumer sees the same data.
- **Testable (DI version):** consumers depend on an interface and can receive a fake.
- **Simple for consumers:** they ask for `IProductCatalog` and never think about lifetime.
- **Safe to refresh:** readers are never blocked and never see half-updated data.

**Cons**

- Shared state is easy to get wrong. Thread safety is the developer's job.
- Data can be **out of date** until the next refresh.
- Lifetime mistakes (captive dependencies) are easy to make and hard to spot.
- It lives for the whole app, so memory is held until shutdown.
- Overused, it becomes hidden global state.

**Known limits**

- **The database is simulated.** With EF Core, the loader would ask an `IDbContextFactory<T>` for a short-lived `DbContext` on each load, because a singleton must not hold one.
- **`Program` refreshes the catalog by hand.** A real application would use a `BackgroundService` that loads it before startup completes and then refreshes it on a timer.
- **"Only one" means one per application.** Two servers have two catalogs.

## 8. Alternatives

| Approach | Difference |
|---|---|
| `static` class | One shared copy, but a hidden dependency that cannot be replaced in tests. |
| Classic GoF Singleton (`private` constructor, `static Instance`, often `Lazy<T>`) | The class enforces uniqueness itself. Still global access and hard to fake. |
| **DI singleton** (this project) | The container keeps it single. The class is ordinary and replaceable. |
| Scoped / Transient service | A new instance per request or per use. Right for per-request or per-user state. |
| `IMemoryCache` / `HybridCache` | Built-in caching with expiration, eviction and size limits. Prefer these when you need per-key expiry instead of hand-rolling a cache. |
| Flyweight | Shares **many** small objects, one per different value. Singleton shares **one**. |
| Factory Method / Builder | Factory decides *which* object. Builder decides *how to assemble* one. Singleton decides *how many* exist. |

## 9. Key Takeaways

- Use a singleton when an object is expensive to build and its state is the same for everyone.
- In .NET, let the DI container keep it single: `AddSingleton`, not `static Instance`.
- A singleton is shared across threads, so make it safe: build a new immutable snapshot, swap it in, and read it once.
- A singleton must never depend on a scoped service.
- Never put per-user or per-request state in a singleton.
- Load it before it is used, and keep the last good data when a refresh fails.

## References

- *Design Patterns: Elements of Reusable Object-Oriented Software*, Gamma, Helm, Johnson, Vlissides
- [Refactoring.Guru: Singleton](https://refactoring.guru/design-patterns/singleton)
- [Microsoft Learn: Dependency injection, service lifetimes](https://learn.microsoft.com/en-us/dotnet/core/extensions/dependency-injection)
- [Microsoft Learn: DbContext configuration, using a DbContext factory](https://learn.microsoft.com/en-us/ef/core/dbcontext-configuration/)
