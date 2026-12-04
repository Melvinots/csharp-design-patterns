# Singleton Pattern

> A C# / .NET example of one shared, thread-safe, in-memory `ProductCatalog` that a background service keeps fresh, with the "only one" guarantee provided by the DI container.

## 1. Intent

Ensure a class has **only one instance** for the lifetime of the application, and give every consumer access to that same instance.

> **Note:** This project uses a **DI-managed singleton** (`AddSingleton`), the form most common in modern .NET. The classic GoF version makes the class enforce its own uniqueness with a private constructor and a `static Instance`. See [Alternatives](#8-alternatives).

## 2. Problem

A web store reads product names and prices on almost every request, but they rarely change. Loading them from the database each time is wasteful, so the first attempt is a catalog class that loads everything into memory:

```csharp
public class ProductService
{
    public Product? Get(int id)
    {
        var catalog = new ProductCatalog();   // loads ALL products from the database, every call
        return catalog.GetById(id);
    }
}
```

When many classes create their own copy:

- **Waste:** every `new` repeats the expensive load, multiplied by every request.
- **Inconsistency:** each copy is loaded at a different moment, so two parts of the app can show different prices for the same product.
- **No single place to refresh:** updating the data means finding every copy.
- **Hard to test:** the class creates its own data source, so a test can't replace it.

The obvious shortcut, a `static` class or a hand-written `static Instance`, shares one copy but hides the dependency, can't be swapped for a fake, and invites global mutable state.

## 3. Real-World Scenario

An online store shows prices on every page. The catalog must:

- be **loaded once**, then read by many requests at the same time,
- **refresh every 10 minutes** in the background without blocking or corrupting readers,
- **keep serving the last good data** if a refresh fails,
- never be served **empty** because the first load hadn't finished,
- be **replaceable in tests**.

There is also a trap. The data comes from the database, and `DbContext` is registered as *scoped* and is not thread-safe. A singleton must not hold one.

## 4. Implementation

**The singleton.** `InMemoryProductCatalog` is a normal class with a public constructor. Uniqueness comes from the registration, not from the class. Its state is an **immutable snapshot** that is replaced as a whole, never edited:

```csharp
public sealed class InMemoryProductCatalog : IProductCatalog
{
    private readonly IProductLoader _loader;
    private readonly SemaphoreSlim _refreshLock = new(1, 1);
    private FrozenDictionary<int, Product> _products = FrozenDictionary<int, Product>.Empty;

    public InMemoryProductCatalog(IProductLoader loader) => _loader = loader;

    public Product? GetById(int id)
    {
        var snapshot = Volatile.Read(ref _products);          // read the field once
        return snapshot.TryGetValue(id, out var product) ? product : null;
    }

    public async Task RefreshAsync(CancellationToken ct)
    {
        await _refreshLock.WaitAsync(ct);                     // one refresh at a time
        try
        {
            var products = await _loader.LoadAllAsync(ct);    // load first, publish later

            var seenIds = new HashSet<int>();
            foreach (var product in products)
                if (!seenIds.Add(product.Id))
                    throw new InvalidOperationException($"The product loader returned duplicate product id {product.Id}.");

            Volatile.Write(ref _products, products.ToFrozenDictionary(p => p.Id));  // swap in one step
        }
        finally { _refreshLock.Release(); }
    }
}
```

**The data source.** The singleton never holds a `DbContext`. The loader asks a factory for a short-lived one on each load:

```csharp
public sealed class EfProductLoader : IProductLoader
{
    private readonly IDbContextFactory<AppDbContext> _contextFactory;
    public EfProductLoader(IDbContextFactory<AppDbContext> contextFactory) => _contextFactory = contextFactory;

    public async Task<IReadOnlyList<Product>> LoadAllAsync(CancellationToken ct)
    {
        await using var db = await _contextFactory.CreateDbContextAsync(ct);
        return await db.Products.AsNoTracking()
            .Select(p => new Product(p.Id, p.Name, p.Price))
            .ToListAsync(ct);
    }
}
```

**The refresh.** A background service warms the catalog before startup completes, then refreshes on a timer. A failed refresh is logged and the old data keeps serving:

```csharp
public override async Task StartAsync(CancellationToken cancellationToken)
{
    await _catalog.RefreshAsync(cancellationToken);   // fail-fast: don't start with an empty catalog
    await base.StartAsync(cancellationToken);
}

protected override async Task ExecuteAsync(CancellationToken stoppingToken)
{
    using var timer = new PeriodicTimer(_options.RefreshInterval);
    while (await timer.WaitForNextTickAsync(stoppingToken))
        await TryRefreshAsync(stoppingToken);          // logs and continues on failure
}
```

**The registration.** This is where "only one" is guaranteed:

```csharp
builder.Services.AddOptions<ProductCatalogOptions>()
    .Bind(builder.Configuration.GetSection(ProductCatalogOptions.SectionName))
    .ValidateDataAnnotations()
    .ValidateOnStart();

builder.Services.AddDbContextFactory<AppDbContext>(o => o.UseSqlite(connectionString));

builder.Services.AddSingleton<IProductLoader, EfProductLoader>();
builder.Services.AddSingleton<IProductCatalog, InMemoryProductCatalog>();   // one instance for the whole app
builder.Services.AddHostedService<ProductCatalogRefreshService>();
```

**The client.** Consumers ask for the interface and never know it is shared:

```csharp
public class PriceService(IProductCatalog catalog)
{
    public decimal? GetPrice(int productId) => catalog.GetById(productId)?.Price;
}
```

### Project Structure

```text
Singleton/
├── Singleton/                                  # console app (generic host)
│   ├── Data/                AppDbContext, DatabaseInitializer
│   ├── Entities/            ProductEntity
│   ├── Models/              Product
│   ├── Features/ProductCatalog/
│   │   ├── Interfaces/      IProductCatalog, IProductLoader
│   │   ├── Services/        InMemoryProductCatalog, EfProductLoader
│   │   ├── ProductCatalogOptions
│   │   └── ProductCatalogRefreshService
│   ├── Migrations/
│   ├── appsettings.json
│   └── Program.cs
├── Singleton.Tests/                            # xUnit + Moq tests
│   ├── Fakes/               FakeProductLoader
│   ├── InMemoryProductCatalogTests.cs
│   ├── ProductCatalogOptionsTests.cs
│   └── ProductCatalogRefreshServiceTests.cs
└── README.md
```

### Running

```bash
dotnet run --project Creational/Singleton/Singleton
dotnet test Creational/Singleton/Singleton.Tests
```

The first run creates `productcatalog.db` (SQLite, git-ignored), applies the migration, and seeds three products.

### Configuration

| Key | Default | Rule |
|---|---|---|
| `ProductCatalog:RefreshInterval` | `00:10:00` | Between 10 seconds and 1 day. Validated at startup. |

## 5. How It Works

```mermaid
classDiagram
    class IProductCatalog {
        <<interface>>
        +GetById(int) Product
        +RefreshAsync(CancellationToken) Task
    }
    class InMemoryProductCatalog {
        -FrozenDictionary _products
        -SemaphoreSlim _refreshLock
        +GetById(int) Product
        +RefreshAsync(CancellationToken) Task
    }
    class IProductLoader {
        <<interface>>
        +LoadAllAsync(CancellationToken) Task
    }
    class EfProductLoader {
        -IDbContextFactory _contextFactory
        +LoadAllAsync(CancellationToken) Task
    }
    class ProductCatalogRefreshService {
        +StartAsync(CancellationToken) Task
        #ExecuteAsync(CancellationToken) Task
    }
    class PriceService

    IProductCatalog <|.. InMemoryProductCatalog
    IProductLoader <|.. EfProductLoader
    InMemoryProductCatalog --> IProductLoader : loads through
    ProductCatalogRefreshService --> IProductCatalog : refreshes
    PriceService --> IProductCatalog : reads
```

| Participant | Responsibility |
|---|---|
| `IProductCatalog` | What consumers depend on: read a product, refresh the data. |
| `InMemoryProductCatalog` | The singleton. Holds the current immutable snapshot and swaps it safely. |
| `IProductLoader` / `EfProductLoader` | Loads all products. Creates a short-lived `DbContext` per call, so it is safe to be a singleton too. |
| `ProductCatalogRefreshService` | Warms the catalog at startup, then refreshes on a timer. |
| `ProductCatalogOptions` | The refresh interval, validated when the app starts. |
| DI container | Creates `InMemoryProductCatalog` once and hands the same instance to everyone. |

**Flow**

1. The host starts. `ProductCatalogRefreshService.StartAsync` calls `RefreshAsync` before the app is considered started. If it fails, startup fails.
2. `RefreshAsync` takes the lock, loads all products, rejects duplicate ids, builds a new `FrozenDictionary`, and swaps the reference in one step.
3. Any number of requests call `GetById` at the same time. Each reads the current snapshot once and looks the product up.
4. Every 10 minutes the timer triggers another refresh. Readers keep using the old snapshot until the new one is swapped in.
5. If a refresh fails or is cancelled, nothing is swapped. The error is logged and the previous data keeps serving.

**Design choices worth noting**

- **Immutable snapshot, swapped whole.** A reader sees either the complete old data or the complete new data, never a half-updated table. Editing a shared `Dictionary` in place while others read it is not thread-safe.
- **Read the field once.** `GetById` copies the reference into a local variable. Reading `_products` twice in one method could mix two different snapshots.
- **Serialized refreshes.** The semaphore means two refreshes never race to publish.
- **Load first, publish later.** A failed load leaves the old snapshot untouched.
- **Factory for `DbContext`.** A singleton must not depend on a scoped service. That mistake is called a *captive dependency*.
- **DI keeps it single, not the class.** The class stays an ordinary class, so tests can create as many instances as they like.
- **Fail fast on the first load.** Serving an empty catalog would silently report every product as missing.

**Service lifetimes**

| Lifetime | One instance per | Typical use |
|---|---|---|
| `Transient` | every injection | Lightweight, stateless services. Builders. |
| `Scoped` | HTTP request (scope) | `DbContext`, per-request services. |
| `Singleton` | the whole application | Shared caches, configuration snapshots, expensive clients. |

**Testing** uses xUnit and Moq and covers:

| Scenario | Expected result |
|---|---|
| `GetById` after a refresh | Returns the product. |
| `GetById` before the first refresh, or for an unknown id | Returns `null`. |
| Refresh with changed data | New snapshot replaces the old one (removed, updated and added products). |
| Loader fails during refresh | Exception thrown, old data kept. |
| Refresh cancelled | `OperationCanceledException`, old data kept. |
| Loader returns duplicate ids | `InvalidOperationException`, old data kept. |
| Five refreshes started at once | Loads run one at a time. |
| Readers running during many refreshes | No product is ever missing or half-updated. |
| Refresh interval inside / outside 10 seconds to 1 day | Valid / invalid. |
| `StartAsync` | Catalog is loaded before it returns. |
| Initial load fails | Startup fails. |
| A later refresh fails | The loop keeps running. |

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
6. **Serving data before the first load finishes.**

## 7. Pros and Cons

**Pros**

- **One load, one copy:** the expensive work happens once, not per request.
- **Consistent:** every consumer sees the same data at the same time.
- **Testable (DI version):** consumers depend on an interface and can receive a fake.
- **Simple for consumers:** they ask for `IProductCatalog` and never think about lifetime.
- **Safe to refresh:** immutable snapshots mean readers are never blocked or corrupted.

**Cons**

- Shared state is easy to get wrong. Thread safety is the developer's job.
- Data can be **stale** up to one refresh interval.
- Lifetime mistakes (captive dependencies) are easy to make and hard to spot.
- It lives for the whole app, so memory is held until shutdown.
- Overused, it becomes hidden global state.

## 8. Alternatives

| Approach | Difference |
|---|---|
| `static` class | One shared copy, but a hidden dependency that cannot be replaced in tests. |
| Classic GoF Singleton (`private` constructor, `static Instance`, often `Lazy<T>`) | The class enforces uniqueness itself. Still global access and hard to fake. |
| **DI singleton** (this project) | The container keeps it single. The class is ordinary and replaceable. |
| Scoped / Transient service | A new instance per request or per use. Right for per-request or per-user state. |
| `IMemoryCache` / `HybridCache` | Built-in caching with expiration, eviction and size limits. Prefer these when you need per-key expiry or cache stampede protection instead of hand-rolling a cache. |
| Factory Method / Builder | Factory decides *which* object. Builder decides *how to assemble* one. Singleton decides *how many* exist. |

## 9. Key Takeaways

- Use a singleton when an object is expensive to build and its state is the same for everyone.
- In .NET, let the DI container keep it single: `AddSingleton`, not `static Instance`.
- A singleton is shared across threads, so make it safe: build a new immutable snapshot, swap it in, and read it once.
- A singleton must never depend on a scoped service. Use a factory such as `IDbContextFactory<T>`.
- Never put per-user or per-request state in a singleton.
- Warm it before it is used, and keep the last good data when a refresh fails.

## References

- *Design Patterns: Elements of Reusable Object-Oriented Software*, Gamma, Helm, Johnson, Vlissides
- [Refactoring.Guru: Singleton](https://refactoring.guru/design-patterns/singleton)
- [Microsoft Learn: Dependency injection, service lifetimes](https://learn.microsoft.com/en-us/dotnet/core/extensions/dependency-injection)
- [Microsoft Learn: Options pattern](https://learn.microsoft.com/en-us/dotnet/core/extensions/options)
- [Microsoft Learn: DbContext configuration, using a DbContext factory](https://learn.microsoft.com/en-us/ef/core/dbcontext-configuration/)
